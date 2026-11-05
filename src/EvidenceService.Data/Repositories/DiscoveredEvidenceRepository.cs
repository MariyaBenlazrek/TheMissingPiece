using EvidenceService.Data.Context;
using EvidenceService.Domain.Entities;
using EvidenceService.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EvidenceService.Data.Repositories;

public sealed class DiscoveredEvidenceRepository(EvidenceDbContext context) : IDiscoveredEvidenceRepository
{
    public async Task<IReadOnlyList<DiscoveredEvidence>> GetByInvestigationAsync(
        Guid investigationId,
        CancellationToken cancellationToken = default) =>
        (await context.DiscoveredEvidences
            .AsNoTracking()
            .Where(item => item.InvestigationId == investigationId)
            .ToListAsync(cancellationToken))
        .OrderBy(item => item.DiscoveredAt)
        .ToArray();

    public Task<bool> ExistsAsync(
        Guid investigationId,
        Guid evidenceId,
        CancellationToken cancellationToken = default) =>
        context.DiscoveredEvidences.AnyAsync(
            item => item.InvestigationId == investigationId && item.EvidenceId == evidenceId,
            cancellationToken);

    public async Task AddAsync(
        DiscoveredEvidence discovery,
        CancellationToken cancellationToken = default)
    {
        try
        {
            context.DiscoveredEvidences.Add(discovery);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            context.Entry(discovery).State = EntityState.Detached;
            throw new DuplicateDiscoveryException("Evidence has already been discovered for this investigation.");
        }
    }
}
