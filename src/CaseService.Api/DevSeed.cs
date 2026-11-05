using CaseService.Data.Repositories;
using CaseService.Domain.Entities;
using CaseService.Domain.Enums;

namespace CaseService.Api;

/// <summary>Inserts one published mystery when <c>dotnet run</c> starts an empty Development database.</summary>
public static class DevSeed
{
    public static readonly Guid CaseId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var config = services.GetRequiredService<IConfiguration>();
        if (!config.GetValue("Seed:Enabled", false)) return;

        var repo = services.GetRequiredService<ICaseRepository>();
        if ((await repo.ListAsync(publishedOnly: false, cancellationToken)).Count > 0) return;

        var mystery = new Case(
            "The Blackwood Murder",
            "A receipt, a watch, and a lie. Lord Blackwood was found dead after dinner.",
            "Lord Blackwood",
            new DateOnly(1924, 10, 14),
            Difficulty.Easy,
            "James killed Lord Blackwood for the inheritance.",
            CaseId);
        mystery.AddSuspect(new Suspect("James", "Valet", "Employee"));
        mystery.AddLocation(new Location("Restaurant", "The receipt was found here."));
        mystery.Publish();
        await repo.AddAsync(mystery, cancellationToken);
        await repo.SaveAsync(cancellationToken);
    }
}