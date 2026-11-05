using EvidenceService.Domain.Entities;

namespace EvidenceService.Data.Repositories;

public interface IDiscoveredEvidenceRepository
{
    Task<IReadOnlyList<DiscoveredEvidence>> GetByInvestigationAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid investigationId,
        Guid evidenceId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        DiscoveredEvidence discovery,
        CancellationToken cancellationToken = default);
}
