using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using ProgressService.Api.Auth;
using ProgressService.Api.Services;
using ProgressService.Data.Context;
using ProgressService.Data.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<ProgressDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Progress") ?? "Data Source=progress.db"));
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IServiceTokenSource, ClientCredentialsTokenSource>();
builder.Services.AddScoped<IProgressSources, ProgressSources>();
builder.Services.AddScoped<IProgressRepository, ProgressRepository>();
builder.Services.AddScoped<IProgressAppService, ProgressAppService>();

RequireAuthConfiguration(builder.Configuration);

// Resource server: the JWT handler validates signature, issuer, audience and lifetime.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.Authority = builder.Configuration["Auth:Authority"];
    o.Audience = builder.Configuration["Auth:Audience"];
    o.MapInboundClaims = false;
    o.TokenValidationParameters.ClockSkew = TimeSpan.Zero;
    if (builder.Environment.IsDevelopment()) o.RequireHttpsMetadata = false;
});
builder.Services.AddHttpClient<IRevocationLookup, HttpRevocationLookup>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Identity"] ?? "http://localhost:5001/");
    client.Timeout = TimeSpan.FromSeconds(2);
}).RemoveAllLoggers();
builder.Services.AddAuthorization(o => o.AddScopePolicies());

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? []).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<ProgressDbContext>().Database.Migrate();

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment()) app.UseHsts();
if (app.Environment.IsDevelopment()) app.MapOpenApi().AllowAnonymous();
app.UseCors();
app.UseAuthentication(); // before authorization
app.UseRevocationGate();
app.UseAuthorization();
app.MapControllers();
app.Run();

static void RequireAuthConfiguration(IConfiguration config)
{
    var authority = config["Auth:Authority"];
    if (!Uri.TryCreate(authority, UriKind.Absolute, out _))
        throw new InvalidOperationException($"Auth:Authority must be an absolute URI (got '{authority}').");
    if (string.IsNullOrWhiteSpace(config["Auth:Audience"]))
        throw new InvalidOperationException("Auth:Audience must be set.");
}

public partial class Program;
