using EvidenceService.Data.Context;
using EvidenceService.Data.Repositories;
using EvidenceService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvidenceService.Api;

/// <summary>Inserts the receipt for the seeded Blackwood case. The case id matches CaseService.Api.DevSeed.</summary>
public static class DevSeed
{
    public static readonly Guid CaseId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var config = services.GetRequiredService<IConfiguration>();
        if (!config.GetValue("Seed:Enabled", false)) return;

        var db = services.GetRequiredService<EvidenceDbContext>();
        if (await db.Evidences.AnyAsync(cancellationToken)) return;

        var receipt = Evidence.Create(
            CaseId,
            "Restaurant Receipt",
            "Shows James at the restaurant at 10 PM.",
            "Restaurant",
            isImportant: true);
        await services.GetRequiredService<IEvidenceRepository>().AddAsync(receipt, cancellationToken);
        await services.GetRequiredService<IClueRepository>().AddAsync(
            Clue.Create(CaseId, "James was at the restaurant", "The receipt places him there at 10 PM.", receipt.EvidenceId),
            cancellationToken);
    }
}