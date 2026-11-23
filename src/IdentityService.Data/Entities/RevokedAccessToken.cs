namespace IdentityService.Data.Entities;

/// <summary>An access-token id that must be rejected until it would have expired.</summary>
public class RevokedAccessToken
{
    public string Jti { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
}
