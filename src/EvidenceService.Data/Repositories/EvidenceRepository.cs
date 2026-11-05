using EvidenceService.Data.Context;
using EvidenceService.Domain.Entities;
using EvidenceService.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EvidenceService.Data.Repositories;

public sealed class EvidenceRepository(EvidenceDbContext context) : IEvidenceRepository
{
    public Task<Evidence?> GetAsync(Guid evidenceId, CancellationToken cancellationToken = default) =>
        context.Evidences.AsNoTracking().FirstOrDefaultAsync(item => item.EvidenceId == evidenceId, cancellationToken);

    public async Task<IReadOnlyList<Evidence>> GetByCaseAsync(Guid caseId, CancellationToken cancellationToken = default) =>
        await context.Evidences.AsNoTracking().Where(item => item.CaseId == caseId).ToListAsync(cancellationToken);

    public async Task AddAsync(Evidence evidence, CancellationToken cancellationToken = default)
    {
        try
        {
            context.Evidences.Add(evidence);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            context.Entry(evidence).State = EntityState.Detached;
            var exists = await context.Evidences.AsNoTracking().AnyAsync(
                item => item.CaseId == evidence.CaseId && item.Name == evidence.Name,
                cancellationToken);
            if (!exists)
                throw;
            throw new DuplicateResourceException("Evidence with this name already exists for the case.");
        }
    }
}
