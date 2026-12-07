using InvestigationService.Api.Authorization;
using InvestigationService.Api.Exceptions;
using InvestigationService.Api.Services;
using InvestigationService.Data.Context;
using InvestigationService.Data.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
// Aspire service defaults: OpenTelemetry, health checks, and service discovery for outgoing HTTP calls.
builder.AddServiceDefaults();

builder.Services.AddControllers();

// Browser origins come from configuration per environment. Bearer tokens are sent in a header, so no credentials are allowed.
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? []).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<InvestigationDbContext>(options =>
    options.UseNpgsql(RequireConnectionString(builder.Configuration, "Investigations")));

builder.Services.AddScoped<IInvestigationRepository, InvestigationRepository>();
builder.Services.AddScoped<InvestigationApplicationService>();

builder.Services.AddHttpClient<IEvidenceClient, EvidenceClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Evidence"] ?? "http://localhost:5004/api/");
});
builder.Services.AddHttpClient<ICaseClient, CaseClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Case"] ?? "http://localhost:5002/");
});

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
    options.AddPolicy("investigations.read", policy => policy.RequireScope("investigations.read"));
    options.AddPolicy("investigations.write", policy => policy.RequireScope("investigations.write"));
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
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

builder.Services.AddSingleton(TimeProvider.System);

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

// Every environment, like the other services: on Azure the database starts empty and runs as Production.
using (var scope = app.Services.CreateScope())
    ApplySchema(scope.ServiceProvider.GetRequiredService<InvestigationDbContext>());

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

static void RequireAuthConfiguration(IConfiguration config)
{
    var authority = config["Auth:Authority"];
    if (!Uri.TryCreate(authority, UriKind.Absolute, out _))
        throw new InvalidOperationException($"Auth:Authority must be an absolute URI (got '{authority}').");
    if (string.IsNullOrWhiteSpace(config["Auth:Audience"]))
        throw new InvalidOperationException("Auth:Audience must be set.");
}

public partial class Program;
