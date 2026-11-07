using EvidenceService.Domain.Entities;

namespace EvidenceService.Data.Repositories;

public interface IDiscoveryRequirementRepository
{
    Task<IReadOnlyList<DiscoveryRequirement>> GetByEvidenceAsync(
        Guid evidenceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DiscoveryRequirement>> GetByEvidenceIdsAsync(
        IReadOnlyCollection<Guid> evidenceIds,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        DiscoveryRequirement requirement,
        CancellationToken cancellationToken = default);
}
