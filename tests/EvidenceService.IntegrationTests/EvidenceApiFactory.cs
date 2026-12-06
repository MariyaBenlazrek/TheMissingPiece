using System.IdentityModel.Tokens.Jwt;
using EvidenceService.Api.Services;
using EvidenceService.Data.Context;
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

namespace EvidenceService.IntegrationTests;

public sealed class EvidenceApiFactory : WebApplicationFactory<Program>
{
    private const string TestIssuer = "https://test-evidence-issuer.example";
    private const string TestAudience = "missingpiece-api";
    private const string TestSigningKey = "test-signing-key-that-is-at-least-32-characters";

    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Authority"] = TestIssuer,
                ["Jwt:Issuer"] = TestIssuer,
                ["Jwt:Audience"] = TestAudience,
                ["Jwt:SigningKey"] = TestSigningKey,
                ["ConnectionStrings:Evidence"] = "Host=unused;Database=evidence"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<EvidenceDbContext>();
            services.RemoveAll<DbContextOptions<EvidenceDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<EvidenceDbContext>>();
            services.AddDbContext<EvidenceDbContext>(options => options.UseSqlite(_connection));
            services.RemoveAll<ICompletedInterviewCount>();
            services.AddSingleton<ICompletedInterviewCount, MutableCompletedInterviews>();
            services.RemoveAll<IInvestigationAccess>();
            services.AddSingleton<IInvestigationAccess, MutableInvestigationAccess>();
            services.RemoveAll<IRevocationLookup>();
            services.AddSingleton<IRevocationLookup>(new NotRevoked());
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Authority = null;
                options.MetadataAddress = null!;
                options.Audience = TestAudience;
                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = TestIssuer,
                    ValidateAudience = true,
                    ValidAudience = TestAudience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(TestSigningKey)),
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
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<EvidenceDbContext>();
        await _connection.OpenAsync();
        await context.Database.EnsureCreatedAsync();
    }

    public static readonly SecurityKey WrongKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes("a-completely-different-key-32-bytes!!"));

    public static string CreateTestJwt(string userId, string scope, string? issuer = null, string? audience = null, TimeSpan? lifetime = null, SecurityKey? key = null)
    {
        var now = DateTime.UtcNow;
        var tokenHandler = new JwtSecurityTokenHandler();
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new System.Security.Claims.ClaimsIdentity(new[]
            {
                new System.Security.Claims.Claim(JwtRegisteredClaimNames.Sub, userId),
                new System.Security.Claims.Claim("scope", scope),
                new System.Security.Claims.Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            }),
            Issuer = issuer ?? TestIssuer,
            Audience = audience ?? TestAudience,
            NotBefore = now.AddMinutes(-5),
            Expires = now.Add(lifetime ?? TimeSpan.FromHours(1)),
            SigningCredentials = new SigningCredentials(
                key ?? new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(TestSigningKey)),
                SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}

public sealed class MutableCompletedInterviews : ICompletedInterviewCount
{
    public int Completed { get; set; } = 100;

    public Task<int> CountCompletedAsync(Guid investigationId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Completed);
}

file sealed class NotRevoked : IRevocationLookup
{
    public Task<RevocationResult> CheckAsync(string jti, CancellationToken ct = default) =>
        Task.FromResult(RevocationResult.Active);
}

public sealed class MutableInvestigationAccess : IInvestigationAccess
{
    public bool Owns { get; set; } = true;

    public Task<bool> OwnsAsync(Guid investigationId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Owns);
}
