using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using CaseService.Api.Services;
using CaseService.Data.Context;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace CaseService.IntegrationTests;

/// <summary>Boots the API with a throwaway database and a test-only signing key (never used outside tests).</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "https://idp.test";
    public const string Audience = "missingpiece-api";
    private static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("test-only-signing-key-32-bytes-minimum!!"));
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Cases", $"Data Source={_db}");
        builder.ConfigureServices(s => s.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
        {
            o.Authority = null;
            o.MetadataAddress = null!;
            o.Audience = Audience;
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = Issuer, ValidAudience = Audience, IssuerSigningKey = Key,
                ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true,
                ValidateIssuerSigningKey = true, ClockSkew = TimeSpan.Zero,
            };
        }));
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<CaseDbContext>();
            s.RemoveAll<DbContextOptions<CaseDbContext>>();
            s.RemoveAll<IDbContextOptionsConfiguration<CaseDbContext>>();
            s.AddDbContext<CaseDbContext>(o => o.UseSqlite($"Data Source={_db}"));
            s.RemoveAll<IRevocationLookup>();
            s.AddSingleton<IRevocationLookup>(new NotRevoked());
        });
    }

    public static string Token(string scope = "", string sub = "user-1", string? issuer = null, string? audience = null,
        TimeSpan? lifetime = null, SecurityKey? key = null)
    {
        var now = DateTime.UtcNow;
        var jwt = new JwtSecurityToken(issuer ?? Issuer, audience ?? Audience,
            [new Claim("sub", sub), new Claim("scope", scope), new Claim("jti", Guid.NewGuid().ToString("N"))],
            notBefore: now.AddMinutes(-10), expires: now.Add(lifetime ?? TimeSpan.FromMinutes(5)),
            signingCredentials: new SigningCredentials(key ?? Key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }

    public HttpClient ClientWith(string? token)
    {
        var c = CreateClient();
        if (token is not null) c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    public static SecurityKey WrongKey => new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a-completely-different-key-32-bytes!!"));

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { File.Delete(_db); } catch { /* best effort */ }
    }
}

file sealed class NotRevoked : IRevocationLookup
{
    public Task<RevocationResult> CheckAsync(string jti, CancellationToken ct = default) =>
        Task.FromResult(RevocationResult.Active);
}
