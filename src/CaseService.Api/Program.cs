using CaseService.Api;
using CaseService.Api.Auth;
using CaseService.Api.Services;
using CaseService.Data.Context;
using CaseService.Data.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<CaseDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Cases") ?? "Data Source=cases.db"));
builder.Services.AddScoped<ICaseRepository, CaseRepository>();
builder.Services.AddScoped<ICaseAppService, CaseAppService>();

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
{
    scope.ServiceProvider.GetRequiredService<CaseDbContext>().Database.Migrate();
    await DevSeed.SeedAsync(scope.ServiceProvider);
}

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
