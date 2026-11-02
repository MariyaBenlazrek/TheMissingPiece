using CaseService.Domain.Entities;

namespace CaseService.Data.Repositories;

public interface ICaseRepository
{
    Task<IReadOnlyList<Case>> ListAsync(bool publishedOnly, CancellationToken ct = default);
    Task<Case?> GetAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Case c, CancellationToken ct = default);
    Task SaveAsync(CancellationToken ct = default);
}
