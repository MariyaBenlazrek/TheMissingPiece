using EvidenceService.Data.Context;
using EvidenceService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvidenceService.Data.Repositories;

public sealed class ClueRepository(EvidenceDbContext context) : IClueRepository
{
    public Task<Clue?> GetAsync(Guid clueId, CancellationToken cancellationToken = default) =>
        context.Clues.AsNoTracking().FirstOrDefaultAsync(item => item.ClueId == clueId, cancellationToken);

    public async Task<IReadOnlyList<Clue>> GetByCaseAsync(Guid caseId, CancellationToken cancellationToken = default) =>
        await context.Clues.AsNoTracking().Where(item => item.CaseId == caseId).ToListAsync(cancellationToken);

    public async Task AddAsync(Clue clue, CancellationToken cancellationToken = default)
    {
        context.Clues.Add(clue);
        await context.SaveChangesAsync(cancellationToken);
    }
}
