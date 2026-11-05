using EvidenceService.Data.Context;
using EvidenceService.Domain.Entities;
using EvidenceService.Domain.Exceptions;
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
        try
        {
            context.Clues.Add(clue);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            context.Entry(clue).State = EntityState.Detached;
            var exists = await context.Clues.AsNoTracking().AnyAsync(
                item => item.CaseId == clue.CaseId && item.Name == clue.Name,
                cancellationToken);
            if (!exists)
                throw;
            throw new DuplicateResourceException("Clue with this name already exists for the case.");
        }
    }
}
