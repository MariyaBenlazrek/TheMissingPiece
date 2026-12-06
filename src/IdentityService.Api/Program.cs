using IdentityService.Api.Auth;
using IdentityService.Domain.Options;
using IdentityService.Api.Services;
using IdentityService.Data.Context;
using IdentityService.Data.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
// Aspire service defaults: OpenTelemetry, health checks, and service discovery for outgoing HTTP calls.
builder.AddServiceDefaults();

// Fail-fast options validation: missing or malformed Auth/ProfilePictures config
// must abort startup with a clear error, not surface on the first request.
builder.Services
    .AddOptions<AuthOptions>()
    .Bind(builder.Configuration.GetSection(AuthOptions.SectionName))
    .Validate(o =>
    {
        try { o.Validate(); return true; }
        catch { return false; }
    }, "Auth:Authority must be an absolute URI and Auth:Audience must be set.")
    .ValidateOnStart();

builder.Services
    .AddOptions<ProfilePictureOptions>()
    .Bind(builder.Configuration.GetSection(ProfilePictureOptions.SectionName))
    .Validate(o =>
    {
        try { o.Validate(); return true; }
        catch { return false; }
    }, "ProfilePictures:Path must be set and must not contain '..'.")
    .ValidateOnStart();

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<IdentityDbContext>(o =>
    o.UseNpgsql(RequireConnectionString(builder.Configuration, "Identity")));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRevokedTokenStore, RevokedTokenStore>();
builder.Services.AddScoped<IRevocationLookup, StoreRevocationLookup>();
// Environment-specific directory; point it at shared persistent storage when running more than one instance.
// Path is validated at startup via ProfilePictureOptions, so no silent fallback here.
builder.Services.AddSingleton<IProfilePictureStore>(sp =>
    new FileProfilePictureStore(
        sp.GetRequiredService<IOptions<ProfilePictureOptions>>().Value.Path));
builder.Services.AddScoped<IUserAppService, UserAppService>();

// Resource server: the JWT handler validates signature, issuer, audience and lifetime.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.Authority = builder.Configuration["Auth:Authority"];
    o.Audience = builder.Configuration["Auth:Audience"];
    o.MapInboundClaims = false;
    o.TokenValidationParameters.ClockSkew = TimeSpan.Zero;
    if (builder.Environment.IsDevelopment()) o.RequireHttpsMetadata = false;
});
builder.Services.AddAuthorization(o => o.AddScopePolicies());

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? []).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    ApplySchema(scope.ServiceProvider.GetRequiredService<IdentityDbContext>());

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment()) app.UseHsts();
if (app.Environment.IsDevelopment()) app.MapOpenApi().AllowAnonymous();
app.UseCors();
app.UseAuthentication(); // before authorization
app.UseRevocationGate();
app.UseAuthorization();
app.MapControllers();
app.MapDefaultEndpoints();
app.Run();

static string RequireConnectionString(IConfiguration configuration, string name)
{
    var value = configuration.GetConnectionString(name);
    if (string.IsNullOrWhiteSpace(value))
        throw new InvalidOperationException($"ConnectionStrings:{name} must be set.");
    return value;
}

static void ApplySchema(DbContext db)
{
    if (db.Database.ProviderName?.Contains("Sqlite", StringComparison.Ordinal) == true)
        db.Database.EnsureCreated();
    else
        db.Database.Migrate();
}

public partial class Program;