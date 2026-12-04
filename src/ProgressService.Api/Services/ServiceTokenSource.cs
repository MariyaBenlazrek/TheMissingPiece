using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProgressService.Api.Services;

/// <summary>Access token that identifies this service (not a player) to other services.</summary>
public interface IServiceTokenSource
{
    /// <returns>A bearer token, or null when no client secret is configured or the identity provider cannot be reached.</returns>
    Task<string?> GetTokenAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// OAuth 2.0 client credentials against the identity provider's token endpoint.
/// The client id and secret come from configuration (user secrets or environment variables), never from source control.
/// The token is cached until 30 seconds before it expires.
/// </summary>
public sealed class ClientCredentialsTokenSource(
    IHttpClientFactory http, IConfiguration config, TimeProvider clock, ILogger<ClientCredentialsTokenSource> logger) : IServiceTokenSource
{
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromSeconds(30);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _token;
    private DateTimeOffset _expiresAt;

    public async Task<string?> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        if (Cached() is { } cached) return cached;

        var clientId = config["ServiceAuth:ClientId"];
        var clientSecret = config["ServiceAuth:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret)) return null;
        var endpoint = config["ServiceAuth:TokenEndpoint"]
            ?? $"{config["Auth:Authority"]?.TrimEnd('/')}/protocol/openid-connect/token";
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var tokenUri)) return null;

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (Cached() is { } fresh) return fresh;

            var client = http.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(5);
            using var request = new HttpRequestMessage(HttpMethod.Post, tokenUri)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = clientId,
                    ["client_secret"] = clientSecret,
                    ["scope"] = config["ServiceAuth:Scope"] ?? "cases.solution",
                }),
            };
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                // The body can echo request details, so only the status is logged.
                logger.LogWarning("Service token request was refused with status {Status}", (int)response.StatusCode);
                return null;
            }

            var body = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
            if (string.IsNullOrWhiteSpace(body?.AccessToken))
            {
                logger.LogWarning("Service token response had no access token");
                return null;
            }

            _token = body.AccessToken;
            var lifetime = TimeSpan.FromSeconds(body.ExpiresIn) - RefreshMargin;
            _expiresAt = clock.GetUtcNow() + (lifetime > TimeSpan.Zero ? lifetime : TimeSpan.Zero);
            return _token;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
        {
            logger.LogWarning("Service token request failed: {Error}", ex.GetType().Name);
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    private string? Cached() => _token is not null && clock.GetUtcNow() < _expiresAt ? _token : null;

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")] public string? AccessToken { get; set; }
        [JsonPropertyName("expires_in")] public int ExpiresIn { get; set; }
    }
}
