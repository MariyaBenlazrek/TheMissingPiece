using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using InvestigationService.Api.Services;
using InvestigationService.Data.Context;

namespace InvestigationService.IntegrationTests;

public sealed class AllowCase : ICaseClient
{
    public Task EnsurePublishedAsync(Guid caseId, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

public sealed class InvestigationApiFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "https://test-issuer.example";
    public const string Audience = "missingpiece-api";
    public const string SigningKey = "test-signing-key-that-is-at-least-32-characters";
    public static readonly SecurityKey WrongKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a-completely-different-key-32-bytes!!"));

    public static string Token(string scope, string sub = "user-1", string? issuer = null, string? audience = null, TimeSpan? lifetime = null, SecurityKey? key = null)
    {
        var now = DateTime.UtcNow;
        var jwt = new JwtSecurityToken(
            issuer ?? Issuer,
            audience ?? Audience,
            [new System.Security.Claims.Claim("sub", sub), new System.Security.Claims.Claim("scope", scope), new System.Security.Claims.Claim("jti", Guid.NewGuid().ToString("N"))],
            notBefore: now.AddMinutes(-5),
            expires: now.Add(lifetime ?? TimeSpan.FromMinutes(5)),
            signingCredentials: new SigningCredentials(
                key ?? new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
                SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }

    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Authority"] = Issuer,
                ["Jwt:Issuer"] = Issuer,
                ["Jwt:Audience"] = Audience,
                ["Jwt:SigningKey"] = SigningKey,
                ["ConnectionStrings:Investigations"] = "Host=unused;Database=investigations"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<InvestigationDbContext>();
            services.RemoveAll<DbContextOptions<InvestigationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<InvestigationDbContext>>();
            services.AddDbContext<InvestigationDbContext>(options => options.UseSqlite(_connection));
            var caseClient = services.SingleOrDefault(d => d.ServiceType == typeof(ICaseClient));
            if (caseClient is not null) services.Remove(caseClient);
            services.AddSingleton<ICaseClient, AllowCase>();
            services.RemoveAll<IRevocationLookup>();
            services.AddSingleton<IRevocationLookup>(new NotRevoked());
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Authority = null;
                options.MetadataAddress = null!;
                options.Audience = Audience;
                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = Issuer,
                    ValidateAudience = true,
                    ValidAudience = Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = JwtRegisteredClaimNames.Sub
                };
            });
        });
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IRevocationLookup>();
            services.AddSingleton<IRevocationLookup>(new NotRevoked());
        });
    }

    public async Task EnsureDatabaseAsync()
    {
        await _connection.OpenAsync();
        using var scope = Services.CreateScope();
        await scope.ServiceProvider
            .GetRequiredService<InvestigationDbContext>()
            .Database.EnsureCreatedAsync();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connection.Dispose();
        }

        base.Dispose(disposing);
    }
}

file sealed class NotRevoked : IRevocationLookup
{
    public Task<RevocationResult> CheckAsync(string jti, CancellationToken ct = default) =>
        Task.FromResult(RevocationResult.Active);
}
