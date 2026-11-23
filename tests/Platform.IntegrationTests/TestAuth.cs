using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Platform.IntegrationTests;

public static class TestAuth
{
    public const string Issuer = "https://idp.test";
    public const string Audience = "missingpiece-api";
    public const string Player = "player-1";
    public const string OtherPlayer = "player-2";

    public const string PlayerScopes =
        "openid profile identity.read identity.write cases.read cases.write " +
        "investigations.read investigations.write evidence.read evidence.write " +
        "interviews.read interviews.write progress.read progress.write";

    public const string AllScopes = PlayerScopes + " progress.admin";

    public static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("test-only-signing-key-32-bytes-minimum!!"));

    public static void Use(IServiceCollection services) =>
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            var config = new OpenIdConnectConfiguration { Issuer = Issuer };
            config.SigningKeys.Add(Key);
            options.Authority = null;
            options.MetadataAddress = null!;
            options.Configuration = config;
            options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(config);
            options.Audience = Audience;
            options.RequireHttpsMetadata = false;
            options.MapInboundClaims = false;
            options.RefreshOnIssuerKeyNotFound = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = Issuer,
                ValidAudience = Audience,
                IssuerSigningKey = Key,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.Zero,
                NameClaimType = JwtRegisteredClaimNames.Sub,
            };
        });

    public static string Token(string sub, string? scope = null) 
    {
        var now = DateTime.UtcNow;
        var jwt = new JwtSecurityToken(
            Issuer,
            Audience,
            [new Claim("sub", sub), new Claim("scope", scope ?? AllScopes), new Claim("jti", Guid.NewGuid().ToString("N"))],
            notBefore: now.AddMinutes(-1),
            expires: now.AddMinutes(30),
            signingCredentials: new SigningCredentials(Key, SecurityAlgorithms.HmacSha256)); // test-only key, never a production secret
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }
}
