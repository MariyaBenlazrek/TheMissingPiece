using System.Net.Http.Headers;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace InvestigationService.Api.Services;

/// <summary>
/// HTTP client for calling the Evidence Service API.
/// Uses service-to-service authentication with a JWT bearer token.
/// </summary>
public class EvidenceClient : IEvidenceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<EvidenceClient> _logger;
    private readonly string _serviceToken;

    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    public EvidenceClient(HttpClient httpClient, IConfiguration configuration, ILogger<EvidenceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.Timeout = RequestTimeout;
        // Generate a service-to-service JWT token
        var jwt = configuration.GetSection("Jwt");
        _serviceToken = GenerateServiceToken(
            jwt["Issuer"]!,
            jwt["Audience"]!,
            jwt["SigningKey"]!
        );

        // Set default bearer token
        _httpClient.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", _serviceToken);
    }

    public async Task<IReadOnlyList<DiscoveredEvidenceDto>> GetEvidenceForInvestigationAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"/discoveries/investigation/{investigationId}";
            var response = await _httpClient.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"Evidence Service returned {response.StatusCode}: {response.ReasonPhrase}");
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var evidence = System.Text.Json.JsonSerializer.Deserialize<List<DiscoveredEvidenceDto>>(
                content,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            );

            return evidence?.AsReadOnly() ?? new List<DiscoveredEvidenceDto>().AsReadOnly();
        }
        catch (Exception ex)
        {
            // Log and return empty list on failure (graceful degradation)
            _logger.LogWarning(ex, "Failed to fetch evidence for investigation {InvestigationId}; returning an empty list.", investigationId);
            return new List<DiscoveredEvidenceDto>().AsReadOnly();
        }
    }

    /// <summary>
    /// Generate a service-to-service JWT token with Evidence API scopes.
    /// </summary>
    private static string GenerateServiceToken(string issuer, string audience, string signingKey)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, "investigation-service"),
                new Claim("scope", "evidence.read")
            }),
            Issuer = issuer,
            Audience = audience,
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                SecurityAlgorithms.HmacSha256Signature
            )
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
