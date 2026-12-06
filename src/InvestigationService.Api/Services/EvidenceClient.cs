using System.Net.Http.Headers;
using System.Text.Json;

namespace InvestigationService.Api.Services;

/// <summary>Reads discoveries from Evidence using the caller's bearer token.</summary>
public class EvidenceClient : IEvidenceClient
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<EvidenceClient> _logger;
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    public EvidenceClient(HttpClient httpClient, IHttpContextAccessor http, ILogger<EvidenceClient> logger)
    {
        _httpClient = httpClient;
        _http = http;
        _logger = logger;
        _httpClient.Timeout = RequestTimeout;
    }

    public async Task<IReadOnlyList<DiscoveredEvidenceResponse>> GetEvidenceForInvestigationAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"discoveries/investigation/{investigationId}");
            CopyBearer(request);
            var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"Evidence Service returned {response.StatusCode}: {response.ReasonPhrase}");

            var evidence = await response.Content.ReadFromJsonAsync<List<DiscoveredEvidenceResponse>>(
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken);
            return evidence?.AsReadOnly() ?? new List<DiscoveredEvidenceResponse>().AsReadOnly();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch evidence for investigation {InvestigationId}; returning an empty list.", investigationId);
            return new List<DiscoveredEvidenceResponse>().AsReadOnly();
        }
    }

    private void CopyBearer(HttpRequestMessage request)
    {
        var header = _http.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(header))
            request.Headers.TryAddWithoutValidation("Authorization", header);
    }
}
