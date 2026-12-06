using EvidenceService.Api;
using EvidenceService.Api.Services;
using EvidenceService.Api.Exceptions;
using EvidenceService.Data.Context;
using EvidenceService.Data.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
// Aspire service defaults: OpenTelemetry, health checks, and service discovery for outgoing HTTP calls.
builder.AddServiceDefaults();

builder.Services.AddControllers();

// Browser origins come from configuration per environment. Bearer tokens are sent in a header, so no credentials are allowed.
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? []).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddDbContext<EvidenceDbContext>(options =>
    options.UseNpgsql(RequireConnectionString(builder.Configuration, "Evidence")));

builder.Services.AddScoped<IEvidenceRepository, EvidenceRepository>();
builder.Services.AddScoped<IClueRepository, ClueRepository>();
builder.Services.AddScoped<IDiscoveredEvidenceRepository, DiscoveredEvidenceRepository>();
builder.Services.AddScoped<IDiscoveryRequirementRepository, DiscoveryRequirementRepository>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<ICompletedInterviewCount, CompletedInterviewClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Interview"] ?? "http://localhost:5005/");
});
builder.Services.AddHttpClient<IInvestigationAccess, InvestigationAccessClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Investigation"] ?? "http://localhost:5003/");
});
builder.Services.AddScoped<EvidenceApplicationService>();

RequireAuthConfiguration(builder.Configuration);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Authority = builder.Configuration["Auth:Authority"];
    options.Audience = builder.Configuration["Auth:Audience"];
    options.MapInboundClaims = false;
    options.TokenValidationParameters.ClockSkew = TimeSpan.Zero;
    if (builder.Environment.IsDevelopment()) options.RequireHttpsMetadata = false;
});
builder.Services.AddHttpClient<IRevocationLookup, HttpRevocationLookup>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Identity"] ?? "http://localhost:5001/");
    client.Timeout = TimeSpan.FromSeconds(2);
}).RemoveAllLoggers();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("evidence.read", p => p.RequireAssertion(ctx =>
        ctx.User.FindAll("scope").Concat(ctx.User.FindAll("scp"))
            .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Contains("evidence.read", StringComparer.Ordinal)));
    options.AddPolicy("evidence.write", p => p.RequireAssertion(ctx =>
        ctx.User.FindAll("scope").Concat(ctx.User.FindAll("scp"))
            .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Contains("evidence.write", StringComparer.Ordinal)));
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser().Build();
});

builder.Services.AddExceptionHandler<EvidenceApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
});

var app = builder.Build();

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseCors();
app.UseAuthentication();
app.UseRevocationGate();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapSwagger().AllowAnonymous();
}

app.MapGet("/api/health", () => Results.Ok()).AllowAnonymous();
app.MapControllers();
app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var database = scope.ServiceProvider.GetRequiredService<EvidenceDbContext>().Database;
    if (database.ProviderName?.Contains("Sqlite", StringComparison.Ordinal) == true)
        database.EnsureCreated();
    else
        await database.MigrateAsync();
    await DevSeed.SeedAsync(scope.ServiceProvider);
}

await app.RunAsync();

static string RequireConnectionString(IConfiguration configuration, string name)
{
    var value = configuration.GetConnectionString(name);
    if (string.IsNullOrWhiteSpace(value))
        throw new InvalidOperationException($"ConnectionStrings:{name} must be set.");
    return value;
}

static void RequireAuthConfiguration(IConfiguration config)
{
    var authority = config["Auth:Authority"];
    if (!Uri.TryCreate(authority, UriKind.Absolute, out _))
        throw new InvalidOperationException($"Auth:Authority must be an absolute URI (got '{authority}').");
    if (string.IsNullOrWhiteSpace(config["Auth:Audience"]))
        throw new InvalidOperationException("Auth:Audience must be set.");
}

public partial class Program;
