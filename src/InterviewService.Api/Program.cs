using InterviewService.Api.Auth;
using InterviewService.Api.Botpress;
using InterviewService.Api.Services;
using InterviewService.Data.Context;
using InterviewService.Data.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
// Aspire service defaults: OpenTelemetry, health checks, and service discovery for outgoing HTTP calls.
builder.AddServiceDefaults();

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<InterviewDbContext>(o =>
    o.UseNpgsql(RequireConnectionString(builder.Configuration, "Interviews")));
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<IInvestigationLookup, InvestigationLookup>(client =>
    client.BaseAddress = new Uri(builder.Configuration["Services:Investigation"] ?? "http://localhost:5003/"));
builder.Services.AddScoped<IInterviewRepository, InterviewRepository>();
builder.Services.AddScoped<IInterviewAppService, InterviewAppService>();

if (string.IsNullOrWhiteSpace(builder.Configuration["Botpress:WebhookId"]))
    builder.Services.AddSingleton<IBotpressClient, ScriptedBotpressClient>();
else if (string.IsNullOrWhiteSpace(builder.Configuration["Botpress:EncryptionKey"])
    || builder.Configuration["Botpress:EncryptionKey"]!.Length < 16)
    throw new InvalidOperationException(
        "Botpress:EncryptionKey must be at least 16 characters when Botpress:WebhookId is set.");
else
    builder.Services.AddHttpClient<IBotpressClient, HttpBotpressClient>();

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
    ApplySchema(scope.ServiceProvider.GetRequiredService<InterviewDbContext>());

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

static void RequireAuthConfiguration(IConfiguration config)
{
    var authority = config["Auth:Authority"];
    if (!Uri.TryCreate(authority, UriKind.Absolute, out _))
        throw new InvalidOperationException($"Auth:Authority must be an absolute URI (got '{authority}').");
    if (string.IsNullOrWhiteSpace(config["Auth:Audience"]))
        throw new InvalidOperationException("Auth:Audience must be set.");
}

public partial class Program;
