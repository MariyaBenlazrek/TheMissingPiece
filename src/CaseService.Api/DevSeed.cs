using CaseService.Data.Repositories;
using CaseService.Domain.Entities;
using CaseService.Domain.Enums;

namespace CaseService.Api;

/// <summary>Inserts The Blackwood Murder, then adds any cast or place that is still missing.</summary>
public static class DevSeed
{
    public static readonly Guid CaseId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly (string Name, string Occupation, string Relationship)[] People =
    [
        ("James", "Valet", "Employee"),
        ("Margaret Blackwood", "Widow", "Wife"),
        ("Edward Blackwood", "Heir", "Son"),
        ("Dr. Helen Crowe", "Physician", "Family doctor"),
        ("Clara Voss", "Guest", "Dinner guest"),
        ("Thomas Reed", "Butler", "Employee"),
        ("Agnes Pike", "Cook", "Employee"),
        ("Walter Hale", "Business partner", "Associate"),
    ];

    private static readonly (string Name, string Description)[] Places =
    [
        ("Restaurant", "The receipt was found here."),
        ("Library", "A pocket watch stopped at 9:40 was found here."),
        ("Dining Room", "A torn dinner menu was found here."),
        ("Hallway", "The physician's bag was found here."),
        ("Garden", "A glove was found by the side door."),
        ("Servants' Hall", "The butler's key ring was found here."),
        ("Kitchen", "The cook's note was found here."),
        ("Study", "A draft will was found here."),
    ];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var config = services.GetRequiredService<IConfiguration>();
        if (!config.GetValue("Seed:Enabled", false)) return;

        var repo = services.GetRequiredService<ICaseRepository>();
        var mystery = await repo.GetAsync(CaseId, cancellationToken);
        if (mystery is null)
        {
            mystery = new Case(
                "The Blackwood Murder",
                "A receipt, a watch, and a lie. Lord Blackwood was found dead after dinner.",
                "Lord Blackwood",
                new DateOnly(1924, 10, 14),
                Difficulty.Easy,
                "James killed Lord Blackwood for the inheritance.",
                CaseId);
            foreach (var person in People)
                mystery.AddSuspect(new Suspect(person.Name, person.Occupation, person.Relationship));
            foreach (var place in Places)
                mystery.AddLocation(new Location(place.Name, place.Description));
            mystery.Publish();
            await repo.AddAsync(mystery, cancellationToken);
        }
        else
        {
            foreach (var person in People)
            {
                if (mystery.Suspects.Any(s => s.Name.Equals(person.Name, StringComparison.OrdinalIgnoreCase))) continue;
                mystery.AddSuspect(new Suspect(person.Name, person.Occupation, person.Relationship));
            }
            foreach (var place in Places)
            {
                if (mystery.Locations.Any(l => l.Name.Equals(place.Name, StringComparison.OrdinalIgnoreCase))) continue;
                mystery.AddLocation(new Location(place.Name, place.Description));
            }
        }

        await repo.SaveAsync(cancellationToken);
    }
}
