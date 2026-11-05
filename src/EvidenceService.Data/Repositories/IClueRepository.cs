using EvidenceService.Domain.Entities;

namespace EvidenceService.Data.Repositories;

public interface IClueRepository
{
    Task<Clue?> GetAsync(Guid clueId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Clue>> GetByCaseAsync(Guid caseId, CancellationToken cancellationToken = default);
    Task AddAsync(Clue clue, CancellationToken cancellationToken = default);
}
