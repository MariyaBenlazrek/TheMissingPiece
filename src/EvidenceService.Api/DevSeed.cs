using EvidenceService.Data.Repositories;
using EvidenceService.Domain.Entities;

namespace EvidenceService.Api;

/// <summary>Inserts Blackwood evidence, then adds any item whose name is still missing.</summary>
public static class DevSeed
{
    public static readonly Guid CaseId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly (string Name, string Description, string Location, bool Important, string Clue, string ClueText)[] Items =
    [
        ("Restaurant Receipt", "Shows James at the restaurant at 10 PM.", "Restaurant", true, "James was at the restaurant", "The receipt places him there at 10 PM."),
        ("Pocket Watch", "Stopped at 9:40, shortly before the body was found.", "Library", true, "The watch stopped at 9:40", "Someone in the library handled it near the time of death."),
        ("Torn Dinner Menu", "Edward's place card is torn from the dinner order.", "Dining Room", false, "Edward argued at dinner", "The torn menu marks the quarrel at the table."),
        ("Physician's Bag", "Contains a bottle of sedative prescribed for Lord Blackwood.", "Hallway", true, "A sedative was in the bag", "Dr. Crowe's sedative was in the house."),
        ("Lady's Glove", "A pale glove dropped by the side door.", "Garden", false, "Someone left by the side door", "The glove belongs to a guest who went into the garden."),
        ("Butler's Key Ring", "The study key is missing from the ring.", "Servants' Hall", true, "The study key is missing", "Thomas's ring no longer holds the study key."),
        ("Cook's Note", "Agnes wrote that a late supper was sent up after ten.", "Kitchen", false, "A late supper was sent up", "The kitchen was still serving after the dinner ended."),
        ("Draft Will", "A draft that leaves a share of the estate to James.", "Study", true, "The will names James", "James stood to inherit."),
    ];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var config = services.GetRequiredService<IConfiguration>();
        if (!config.GetValue("Seed:Enabled", false)) return;

        var evidence = services.GetRequiredService<IEvidenceRepository>();
        var clues = services.GetRequiredService<IClueRepository>();
        var existingEvidence = await evidence.GetByCaseAsync(CaseId, cancellationToken);
        var existingClues = await clues.GetByCaseAsync(CaseId, cancellationToken);

        foreach (var item in Items)
        {
            var found = existingEvidence.FirstOrDefault(e => e.Name.Equals(item.Name, StringComparison.OrdinalIgnoreCase));
            if (found is null)
            {
                found = Evidence.Create(CaseId, item.Name, item.Description, item.Location, item.Important);
                await evidence.AddAsync(found, cancellationToken);
            }
            if (existingClues.Any(c => c.Name.Equals(item.Clue, StringComparison.OrdinalIgnoreCase))) continue;
            await clues.AddAsync(Clue.Create(CaseId, item.Clue, item.ClueText, found.EvidenceId), cancellationToken);
        }
    }
}
