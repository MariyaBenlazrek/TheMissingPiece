using System.IdentityModel.Tokens.Jwt;
using InvestigationService.Api.Authorization;
using InvestigationService.Api.Exceptions;
using InvestigationService.Api.Services;
using InvestigationService.Data.Context;
using InvestigationService.Data.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Add CORS for local development
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowLocalhost", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=(localdb)\\mssqllocaldb;Database=InvestigationServiceDb;Trusted_Connection=true;";
builder.Services.AddDbContext<InvestigationDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddScoped<IInvestigationRepository, InvestigationRepository>();
builder.Services.AddScoped<InvestigationApplicationService>();

// Add HTTP client for Evidence Service
builder.Services.AddHttpClient<IEvidenceClient, EvidenceClient>(client =>
{
    var evidenceServiceUrl = builder.Configuration.GetConnectionString("EvidenceServiceUrl") 
        ?? "http://localhost:45449/api";
    client.BaseAddress = new Uri(evidenceServiceUrl);
});


var jwt = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = jwt["Authority"];
        options.Audience = jwt["Audience"];
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateLifetime = true,
             ClockSkew = TimeSpan.Zero,
            ValidateIssuerSigningKey = true,
             IssuerSigningKey = string.IsNullOrWhiteSpace(jwt["SigningKey"])
                 ? null
                 : new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwt["SigningKey"]!)),
            NameClaimType = JwtRegisteredClaimNames.Sub
        };
    });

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
app.UseCors("AllowLocalhost");
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapSwagger().AllowAnonymous();
}

app.MapGet("/health", () => Results.Ok()).AllowAnonymous();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<InvestigationDbContext>().Database.Migrate();
}

app.Run();

public partial class Program;
