using Microsoft.EntityFrameworkCore;
using ProgressService.Data.Context;
using ProgressService.Domain.Entities;

namespace ProgressService.Data.Repositories;

public class ProgressRepository(ProgressDbContext db) : IProgressRepository
{
    public Task<InvestigationProgress?> GetAsync(Guid investigationId, CancellationToken ct = default) =>
        db.Scorecards.Include(p => p.Attempts).FirstOrDefaultAsync(p => p.InvestigationId == investigationId, ct);

    public async Task<IReadOnlyList<InvestigationProgress>> ListByOwnerAsync(string ownerSubject, CancellationToken ct = default) =>
        await db.Scorecards.AsNoTracking()
            .Include(p => p.Attempts)
            .Where(p => p.OwnerSubject == ownerSubject)
            .OrderBy(p => p.InvestigationId)
            .ToListAsync(ct);

    public async Task AddAsync(InvestigationProgress progress, CancellationToken ct = default) =>
        await db.Scorecards.AddAsync(progress, ct);

    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
