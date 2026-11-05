namespace InvestigationService.Api.Services;

/// <summary>
/// Client for calling the Evidence Service API.
/// </summary>
public interface IEvidenceClient
{
    /// <summary>
    /// Get all evidence for a specific investigation.
    /// </summary>
    Task<IReadOnlyList<DiscoveredEvidenceDto>> GetEvidenceForInvestigationAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO representing discovered evidence from the Evidence Service.
/// </summary>
public class DiscoveredEvidenceDto
{
    public Guid DiscoveryId { get; set; }
    public Guid InvestigationId { get; set; }
    public Guid EvidenceId { get; set; }
    public DateTimeOffset DiscoveredAt { get; set; }
}
