using IdentityService.Data.Repositories;

namespace IdentityService.Api.Services;

public enum RevocationResult { Active, Revoked, Unavailable }

public interface IRevocationLookup
{
    Task<RevocationResult> CheckAsync(string jti, CancellationToken ct = default);
}

/// <summary>Identity reads its own table. It does not call itself over HTTP.</summary>
public sealed class StoreRevocationLookup(IRevokedTokenStore store) : IRevocationLookup
{
    public async Task<RevocationResult> CheckAsync(string jti, CancellationToken ct = default) =>
        await store.IsRevokedAsync(jti, ct) ? RevocationResult.Revoked : RevocationResult.Active;
}
