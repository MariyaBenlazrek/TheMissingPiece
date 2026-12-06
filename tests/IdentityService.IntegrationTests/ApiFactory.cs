using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using IdentityService.Data.Context;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace IdentityService.IntegrationTests;

/// <summary>Boots the API with a throwaway database and a test-only signing key (never used outside tests).</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "https://idp.test";
    public const string Audience = "missingpiece-api";
    private static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("test-only-signing-key-32-bytes-minimum!!"));
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
    public string PicturesDir { get; } = Path.Combine(Path.GetTempPath(), $"pics-{Guid.NewGuid():N}");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Identity", $"Data Source={_db}");
        builder.UseSetting("ProfilePictures:Path", PicturesDir);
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
            s.RemoveAll<IdentityDbContext>();
            s.RemoveAll<DbContextOptions<IdentityDbContext>>();
            s.RemoveAll<IDbContextOptionsConfiguration<IdentityDbContext>>();
            s.AddDbContext<IdentityDbContext>(o => o.UseSqlite($"Data Source={_db}"));
        });
    }

    public static string Token(string scope = "", string sub = "user-1", string? issuer = null, string? audience = null,
        TimeSpan? lifetime = null, SecurityKey? key = null, bool includeJti = true)
    {
        var now = DateTime.UtcNow;
        var claims = new List<Claim> { new("sub", sub), new("scope", scope) };
        if (includeJti) claims.Add(new Claim("jti", Guid.NewGuid().ToString()));
        var jwt = new JwtSecurityToken(issuer ?? Issuer, audience ?? Audience,
            claims,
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
        try { File.Delete(_db); if (Directory.Exists(PicturesDir)) Directory.Delete(PicturesDir, true); } catch { /* best effort */ }
    }
}
