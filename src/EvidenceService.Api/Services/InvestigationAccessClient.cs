namespace EvidenceService.Api.Services;

public interface IInvestigationAccess
{
    /// <summary>True only when the caller's bearer token owns the investigation.</summary>
    Task<bool> OwnsAsync(Guid investigationId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Asks Investigation's access route, which does not load discoveries.
/// Any failure is treated as not owned, and the token is not logged.
/// </summary>
public sealed class InvestigationAccessClient(HttpClient http, IHttpContextAccessor accessor) : IInvestigationAccess
{
    public async Task<bool> OwnsAsync(Guid investigationId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/investigations/{investigationId}/access");
        var header = accessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(header))
            request.Headers.TryAddWithoutValidation("Authorization", header);

        try
        {
            var response = await http.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }
}
