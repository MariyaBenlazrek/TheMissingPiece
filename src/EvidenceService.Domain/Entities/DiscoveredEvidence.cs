namespace EvidenceService.Domain.Entities;

public sealed class DiscoveredEvidence
{
    public Guid DiscoveryId { get; private set; }
    public Guid InvestigationId { get; private set; }
    public Guid EvidenceId { get; private set; }
    public DateTimeOffset DiscoveredAt { get; private set; }

    private DiscoveredEvidence() { }

    public static DiscoveredEvidence Create(
        Guid investigationId,
        Guid evidenceId,
        DateTimeOffset discoveredAt)
    {
        if (investigationId == Guid.Empty)
            throw new ArgumentException("Investigation ID is required.", nameof(investigationId));
        if (evidenceId == Guid.Empty)
            throw new ArgumentException("Evidence ID is required.", nameof(evidenceId));

        return new DiscoveredEvidence
        {
            DiscoveryId = Guid.NewGuid(),
            InvestigationId = investigationId,
            EvidenceId = evidenceId,
            DiscoveredAt = discoveredAt
        };
    }
}
