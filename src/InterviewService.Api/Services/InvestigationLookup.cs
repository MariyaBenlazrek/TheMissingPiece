namespace InterviewService.Api.Services;

public interface IInvestigationLookup
{
    Task<bool> OwnsAsync(Guid investigationId, CancellationToken cancellationToken = default);
}

/// <summary>Confirms the caller owns the investigation before an interview starts.</summary>
public class InvestigationLookup(HttpClient http, IHttpContextAccessor accessor) : IInvestigationLookup
{
    public async Task<bool> OwnsAsync(Guid investigationId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/investigations/{investigationId}");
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
