using CaseService.Data.Context;
using CaseService.Domain.Entities;
using CaseService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CaseService.Data.Repositories;

public class CaseRepository(CaseDbContext db) : ICaseRepository
{
    public async Task<IReadOnlyList<Case>> ListAsync(bool publishedOnly, CancellationToken ct = default) =>
        await db.Cases.AsNoTracking()
            .Where(c => !publishedOnly || c.Status == CaseStatus.Published)
            .OrderBy(c => c.Title).ToListAsync(ct);

    // Tracked: callers mutate (publish, add suspects) then SaveAsync.
    public Task<Case?> GetAsync(Guid id, CancellationToken ct = default) =>
        db.Cases.Include(c => c.Suspects).Include(c => c.Locations).FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AddAsync(Case c, CancellationToken ct = default) => await db.Cases.AddAsync(c, ct);

    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
