using EvidenceService.Domain.Entities;

namespace EvidenceService.Data.Repositories;

public interface IEvidenceRepository
{
    Task<Evidence?> GetAsync(Guid evidenceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Evidence>> GetByCaseAsync(Guid caseId, CancellationToken cancellationToken = default);
    Task AddAsync(Evidence evidence, CancellationToken cancellationToken = default);
}
