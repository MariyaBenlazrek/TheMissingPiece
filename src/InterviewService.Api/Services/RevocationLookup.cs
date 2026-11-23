namespace InterviewService.Api.Services;

public enum RevocationResult { Active, Revoked, Unavailable }

public interface IRevocationLookup
{
    Task<RevocationResult> CheckAsync(string jti, CancellationToken ct = default);
}

/// <summary>
/// Asks Identity whether a token id is revoked. The access token is not forwarded.
/// Failures are a fixed log line: the address, token, and body are never written.
/// </summary>
public sealed class HttpRevocationLookup(HttpClient http, ILogger<HttpRevocationLookup> log) : IRevocationLookup
{
    public async Task<RevocationResult> CheckAsync(string jti, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.GetAsync("api/revocations/" + Uri.EscapeDataString(jti), ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return RevocationResult.Revoked;
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return RevocationResult.Active;
            log.LogWarning("Revocation check failed.");
            return RevocationResult.Unavailable;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            log.LogWarning("Revocation check failed.");
            return RevocationResult.Unavailable;
        }
    }
}
