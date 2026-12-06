namespace InvestigationService.Api.Services;

/// <summary>
/// Client for calling the Evidence Service API.
/// </summary>
public interface IEvidenceClient
{
    /// <summary>
    /// Get all evidence for a specific investigation.
    /// </summary>
    Task<IReadOnlyList<DiscoveredEvidenceResponse>> GetEvidenceForInvestigationAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default);
}
