using System.Text.Json;

namespace ProgressService.Api.Services;

public record LiveCounts(int Evidence, int TotalEvidence, int Suspects, int TotalSuspects, int Clues, int TotalClues);

public interface IProgressSources
{
    Task<LiveCounts?> TryLoadAsync(Guid investigationId, CancellationToken cancellationToken = default);
}

/// <summary>Reads live counts from Investigation, Case, Evidence, and Interview. Returns null if any call fails.</summary>
public class ProgressSources(IHttpClientFactory http, IHttpContextAccessor accessor, IConfiguration config) : IProgressSources
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public async Task<LiveCounts?> TryLoadAsync(Guid investigationId, CancellationToken cancellationToken = default)
    {
        try
        {
            var investigation = await GetAsync<CaseRef>(config["Services:Investigation"] ?? "http://localhost:5003/",
                $"api/investigations/{investigationId}", cancellationToken);
            if (investigation is null || investigation.CaseId == Guid.Empty) return null;

            var caseDetail = await GetAsync<CaseDetail>(config["Services:Case"] ?? "http://localhost:5002/",
                $"api/cases/{investigation.CaseId}", cancellationToken);
            var evidence = await GetAsync<List<IdRef>>(config["Services:Evidence"] ?? "http://localhost:5004/api/",
                $"evidence/case/{investigation.CaseId}", cancellationToken);
            var discoveries = await GetAsync<List<IdRef>>(config["Services:Evidence"] ?? "http://localhost:5004/api/",
                $"discoveries/investigation/{investigationId}", cancellationToken);
            var clues = await GetAsync<List<ClueRef>>(config["Services:Evidence"] ?? "http://localhost:5004/api/",
                $"clues/case/{investigation.CaseId}", cancellationToken);
            var interviews = await GetAsync<List<InterviewRef>>(config["Services:Interview"] ?? "http://localhost:5005/",
                $"api/interviews?investigationId={investigationId}", cancellationToken);
            if (caseDetail is null || evidence is null || discoveries is null || clues is null || interviews is null)
                return null;

            var discoveredIds = discoveries.Select(d => d.EvidenceId).ToHashSet();
            var clueTotal = Math.Max(clues.Count, 1);
            var cluesFound = Math.Min(clueTotal, clues.Count(c => c.RequiredEvidenceId is { } id && discoveredIds.Contains(id)));
            return new LiveCounts(
                Math.Min(evidence.Count, discoveries.Count),
                Math.Max(evidence.Count, 1),
                interviews.Count(i => i.Status == 1),
                Math.Max(caseDetail.Suspects?.Count ?? 0, 1),
                cluesFound,
                clueTotal);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<T?> GetAsync<T>(string baseAddress, string path, CancellationToken cancellationToken)
    {
        var client = http.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(2);
        client.BaseAddress = new Uri(baseAddress);
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        var header = accessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(header))
            request.Headers.TryAddWithoutValidation("Authorization", header);
        var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) return default;
        return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken);
    }

    private sealed class CaseRef { public Guid CaseId { get; set; } }
    private sealed class CaseDetail { public List<IdRef>? Suspects { get; set; } }
    private sealed class IdRef { public Guid EvidenceId { get; set; } }
    private sealed class ClueRef { public Guid? RequiredEvidenceId { get; set; } }
    private sealed class InterviewRef { public int Status { get; set; } }
}
