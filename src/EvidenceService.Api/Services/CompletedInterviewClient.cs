using System.Text.Json;
using EvidenceService.Domain.Exceptions;

namespace EvidenceService.Api.Services;

public interface ICompletedInterviewCount
{
    Task<int> CountCompletedAsync(Guid investigationId, CancellationToken cancellationToken = default);
}

/// <summary>Counts completed interviews by calling Interview with the player's bearer token.</summary>
public sealed class CompletedInterviewClient(HttpClient http, IHttpContextAccessor accessor) : ICompletedInterviewCount
{
    public async Task<int> CountCompletedAsync(Guid investigationId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/interviews?investigationId={investigationId}");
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
            throw new InterviewUnavailableException(ex.Message);
        }

        if (!response.IsSuccessStatusCode)
            throw new InterviewUnavailableException($"Interview Service returned {(int)response.StatusCode}.");

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
            throw new InterviewUnavailableException("Interview Service did not return a list.");

        var completed = 0;
        foreach (var session in doc.RootElement.EnumerateArray())
        {
            if (!session.TryGetProperty("status", out var status)) continue;
            if (status.ValueKind == JsonValueKind.Number && status.GetInt32() == 1)
                completed++;
            else if (status.ValueKind == JsonValueKind.String && status.GetString() == "Completed")
                completed++;
        }
        return completed;
    }
}
