using InvestigationService.Api.Exceptions;

namespace InvestigationService.Api.Services;

public interface ICaseClient
{
    Task EnsurePublishedAsync(Guid caseId, CancellationToken cancellationToken = default);
}

/// <summary>Confirms a case exists and is visible to the caller before an investigation starts.</summary>
public class CaseClient(HttpClient http, IHttpContextAccessor accessor) : ICaseClient
{
    public async Task EnsurePublishedAsync(Guid caseId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/cases/{caseId}");
        var header = accessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(header))
            request.Headers.TryAddWithoutValidation("Authorization", header);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new CaseServiceUnavailableException(ex.Message);
        }

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            throw new CaseNotFoundException("The case does not exist or is not published.");
        if (!response.IsSuccessStatusCode)
            throw new CaseServiceUnavailableException($"Case Service returned {(int)response.StatusCode}.");
    }
}
