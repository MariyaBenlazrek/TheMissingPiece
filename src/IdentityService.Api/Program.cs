using IdentityService.Api.Auth;
using IdentityService.Api.Services;
using IdentityService.Data.Context;
using IdentityService.Data.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<IdentityDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Identity") ?? "Data Source=identity.db"));
builder.Services.AddScoped<IUserRepository, UserRepository>();
// Environment-specific directory; point it at shared persistent storage when running more than one instance.
builder.Services.AddSingleton<IProfilePictureStore>(_ =>
    new FileProfilePictureStore(builder.Configuration["ProfilePictures:Path"] ?? "profile-pictures"));
builder.Services.AddScoped<IUserAppService, UserAppService>();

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
    scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.Migrate();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseCors();
app.UseAuthentication(); // before authorization
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program;
