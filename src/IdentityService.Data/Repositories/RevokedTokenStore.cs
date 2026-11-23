using IdentityService.Data.Context;
using IdentityService.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Data.Repositories;

public interface IRevokedTokenStore
{
    Task RevokeAsync(string jti, DateTime expiresAt, CancellationToken ct = default);
    Task<bool> IsRevokedAsync(string jti, CancellationToken ct = default);
}

public class RevokedTokenStore(IdentityDbContext db) : IRevokedTokenStore
{
    public async Task RevokeAsync(string jti, DateTime expiresAt, CancellationToken ct = default)
    {
        var existing = await db.RevokedTokens.FindAsync([jti], ct);
        if (existing is null)
            db.RevokedTokens.Add(new RevokedAccessToken { Jti = jti, ExpiresAt = expiresAt });
        else if (existing.ExpiresAt < expiresAt)
            existing.ExpiresAt = expiresAt;
        await db.SaveChangesAsync(ct);
    }

    public Task<bool> IsRevokedAsync(string jti, CancellationToken ct = default) =>
        db.RevokedTokens.AnyAsync(t => t.Jti == jti && t.ExpiresAt > DateTime.UtcNow, ct);
}
