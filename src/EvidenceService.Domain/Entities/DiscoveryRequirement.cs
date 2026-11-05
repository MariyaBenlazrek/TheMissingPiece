namespace EvidenceService.Domain.Entities;

public sealed class DiscoveryRequirement
{
    public Guid RequirementId { get; private set; }
    public Guid EvidenceId { get; private set; }
    public Guid RequiredEvidenceId { get; private set; }

    private DiscoveryRequirement() { }

    public static DiscoveryRequirement Create(Guid evidenceId, Guid requiredEvidenceId)
    {
        if (evidenceId == Guid.Empty)
            throw new ArgumentException("Evidence ID is required.", nameof(evidenceId));
        if (requiredEvidenceId == Guid.Empty)
            throw new ArgumentException("Required evidence ID is required.", nameof(requiredEvidenceId));
        if (evidenceId == requiredEvidenceId)
            throw new ArgumentException("Evidence cannot require itself.", nameof(requiredEvidenceId));

        return new DiscoveryRequirement
        {
            RequirementId = Guid.NewGuid(),
            EvidenceId = evidenceId,
            RequiredEvidenceId = requiredEvidenceId
        };
    }
}
