using System.IdentityModel.Tokens.Jwt;
using IdentityService.Data.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Api.Controllers;

[ApiController]
public class SessionsController(IRevokedTokenStore store) : ControllerBase
{
    /// <summary>Revokes the caller's current access token. The id comes from the validated token, not the body.</summary>
    [HttpPost("api/users/me/logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var jti = User.FindFirst("jti")?.Value;
        if (string.IsNullOrWhiteSpace(jti)) return Unauthorized();
        if (!TryExpiry(out var expiresAt)) return Unauthorized();
        await store.RevokeAsync(jti, expiresAt, ct);
        return NoContent();
    }

    /// <summary>
    /// Empty 204 when this token id is revoked, 404 when it is not.
    /// Anonymous so the other APIs can ask without a service credential. The body is always empty.
    /// </summary>
    [HttpGet("api/revocations/{jti}")]
    [AllowAnonymous]
    public async Task<IActionResult> Lookup(string jti, CancellationToken ct) =>
        await store.IsRevokedAsync(jti, ct) ? NoContent() : NotFound();

    private bool TryExpiry(out DateTime expiresAt)
    {
        var exp = User.FindFirst("exp")?.Value;
        if (long.TryParse(exp, out var unix))
        {
            expiresAt = DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime;
            return true;
        }

        var header = Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        if (!header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            expiresAt = default;
            return false;
        }

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(header[prefix.Length..].Trim());
        var jti = User.FindFirst("jti")?.Value;
        if (!string.Equals(jwt.Id, jti, StringComparison.Ordinal))
        {
            expiresAt = default;
            return false;
        }

        expiresAt = jwt.ValidTo;
        return expiresAt > DateTime.UtcNow;
    }
}
