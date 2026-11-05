using ProgressService.Domain.Entities;

namespace ProgressService.Data.Repositories;

public interface IProgressRepository
{
    Task<InvestigationProgress?> GetAsync(Guid investigationId, CancellationToken ct = default);
    Task<IReadOnlyList<InvestigationProgress>> ListByOwnerAsync(string ownerSubject, CancellationToken ct = default);
    Task AddAsync(InvestigationProgress progress, CancellationToken ct = default);
    Task SaveAsync(CancellationToken ct = default);
}
