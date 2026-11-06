using InterviewService.Api.Auth;
using InterviewService.Api.Botpress;
using InterviewService.Api.Services;
using InterviewService.Data.Context;
using InterviewService.Data.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<InterviewDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Interviews") ?? "Data Source=interviews.db"));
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

// Resource server: the JWT handler validates signature, issuer, audience and lifetime.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.Authority = builder.Configuration["Auth:Authority"];
    o.Audience = builder.Configuration["Auth:Audience"];
    o.MapInboundClaims = false;
    if (builder.Environment.IsDevelopment()) o.RequireHttpsMetadata = false;
});
builder.Services.AddAuthorization(o => o.AddScopePolicies());

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? []).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<InterviewDbContext>().Database.Migrate();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseCors();
app.UseAuthentication(); // before authorization
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program;
