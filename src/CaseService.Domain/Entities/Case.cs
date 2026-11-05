using CaseService.Domain.Enums;
using CaseService.Domain.Exceptions;

namespace CaseService.Domain.Entities;

public class Case
{
    private readonly List<Suspect> _suspects = [];
    private readonly List<Location> _locations = [];

    private Case() { Title = Description = Victim = Solution = string.Empty; }

    public Case(string title, string description, string victim, DateOnly date, Difficulty difficulty, string solution, Guid? id = null)
    {
        Id = id is { } supplied && supplied != Guid.Empty ? supplied : Guid.NewGuid();
        Title = Require(title, nameof(title));
        Description = Require(description, nameof(description));
        Victim = Require(victim, nameof(victim));
        Solution = Require(solution, nameof(solution));
        Date = date;
        Difficulty = difficulty;
        Status = CaseStatus.Draft;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public string Victim { get; private set; }
    public DateOnly Date { get; private set; }
    public Difficulty Difficulty { get; private set; }
    public CaseStatus Status { get; private set; }
    /// <summary>Hidden from players; only admins see it.</summary>
    public string Solution { get; private set; }
    public IReadOnlyCollection<Suspect> Suspects => _suspects;
    public IReadOnlyCollection<Location> Locations => _locations;

    public void AddSuspect(Suspect s) => _suspects.Add(s);
    public void AddLocation(Location l) => _locations.Add(l);

    public void Publish()
    {
        if (_suspects.Count == 0) throw new DomainException("A case needs at least one suspect to be published.");
        if (_locations.Count == 0) throw new DomainException("A case needs at least one location to be published.");
        Status = CaseStatus.Published;
    }

    public void Unpublish() => Status = CaseStatus.Draft;

    private static string Require(string v, string field) =>
        string.IsNullOrWhiteSpace(v) ? throw new DomainException($"{field} is required.") : v.Trim();
}
