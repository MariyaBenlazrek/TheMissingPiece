using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using ProgressService.Data.Context;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using ProgressService.Api.Services;

namespace ProgressService.IntegrationTests;

/// <summary>Boots the API with a throwaway database and a test-only signing key (never used outside tests).</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "https://idp.test";
    public const string Audience = "missingpiece-api";
    private static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("test-only-signing-key-32-bytes-minimum!!"));
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Progress", $"Data Source={_db}");
        builder.UseSetting("Auth:Authority", Issuer);
        builder.ConfigureServices(s =>
        {
            s.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
            {
                // A set authority makes every authenticated request wait on the identity provider.
                o.Authority = null;
                o.MetadataAddress = null!;
                o.BackchannelTimeout = TimeSpan.FromMilliseconds(50);
                o.Configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                o.Configuration.SigningKeys.Add(Key);
                o.Audience = Audience;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = Issuer, ValidAudience = Audience, IssuerSigningKey = Key,
                    ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true,
                    ValidateIssuerSigningKey = true, ClockSkew = TimeSpan.Zero,
                };
            });
        });
        // After the app's registration. A handler on the HTTP factory did not stop the socket waits.
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<ProgressDbContext>();
            s.RemoveAll<DbContextOptions<ProgressDbContext>>();
            s.RemoveAll<IDbContextOptionsConfiguration<ProgressDbContext>>();
            s.AddDbContext<ProgressDbContext>(o => o.UseSqlite($"Data Source={_db}"));
            s.RemoveAll<IProgressSources>();
            s.AddSingleton<IProgressSources, NoLiveServices>();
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

    /// <summary>Same result as a service that cannot be reached, without opening a socket.</summary>
    private sealed class NoLiveServices : IProgressSources
    {
        public Task<LiveCounts?> TryLoadAsync(Guid investigationId, CancellationToken cancellationToken = default) =>
            Task.FromResult<LiveCounts?>(null);

        public Task<InvestigationRef?> TryInvestigationAsync(Guid investigationId, CancellationToken cancellationToken = default) =>
            Task.FromResult<InvestigationRef?>(null);

        public Task<CaseSolution?> TrySolutionAsync(Guid caseId, CancellationToken cancellationToken = default) =>
            Task.FromResult<CaseSolution?>(null);
    }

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
