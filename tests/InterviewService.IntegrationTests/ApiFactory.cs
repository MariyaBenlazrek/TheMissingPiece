using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using InterviewService.Api.Botpress;
using InterviewService.Api.Services;
using InterviewService.Data.Context;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace InterviewService.IntegrationTests;

/// <summary>Boots the API with a throwaway database, a test-only signing key, and a fake Botpress client.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "https://idp.test";
    public const string Audience = "missingpiece-api";
    public FakeBotpressClient Bot { get; } = new();
    private static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("test-only-signing-key-32-bytes-minimum!!"));
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Interviews", $"Data Source={_db}");
        builder.UseSetting("Botpress:WebhookId", "");
        builder.ConfigureServices(s =>
        {
            s.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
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
            });
            var existing = s.Single(d => d.ServiceType == typeof(IBotpressClient));
            s.Remove(existing);
            s.AddSingleton<IBotpressClient>(Bot);
            var lookup = s.SingleOrDefault(d => d.ServiceType == typeof(IInvestigationLookup));
            if (lookup is not null) s.Remove(lookup);
            s.AddSingleton<IInvestigationLookup>(new AllowInvestigation());
        });
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<InterviewDbContext>();
            s.RemoveAll<DbContextOptions<InterviewDbContext>>();
            s.RemoveAll<IDbContextOptionsConfiguration<InterviewDbContext>>();
            s.AddDbContext<InterviewDbContext>(o => o.UseSqlite($"Data Source={_db}"));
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
