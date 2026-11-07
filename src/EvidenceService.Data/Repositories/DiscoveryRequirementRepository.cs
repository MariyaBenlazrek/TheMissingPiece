using EvidenceService.Data.Context;
using EvidenceService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvidenceService.Data.Repositories;

public sealed class DiscoveryRequirementRepository(EvidenceDbContext context) : IDiscoveryRequirementRepository
{
    public async Task<IReadOnlyList<DiscoveryRequirement>> GetByEvidenceAsync(
        Guid evidenceId,
        CancellationToken cancellationToken = default) =>
        await context.DiscoveryRequirements
            .AsNoTracking()
            .Where(item => item.EvidenceId == evidenceId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DiscoveryRequirement>> GetByEvidenceIdsAsync(
        IReadOnlyCollection<Guid> evidenceIds,
        CancellationToken cancellationToken = default)
    {
        if (evidenceIds.Count == 0) return [];
        return await context.DiscoveryRequirements
            .AsNoTracking()
            .Where(item => evidenceIds.Contains(item.EvidenceId))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        DiscoveryRequirement requirement,
        CancellationToken cancellationToken = default)
    {
        context.DiscoveryRequirements.Add(requirement);
        await context.SaveChangesAsync(cancellationToken);
    }
}
