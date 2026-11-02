namespace CaseService.Domain.Entities;

public class Suspect
{
    private Suspect() { Name = Occupation = Relationship = string.Empty; }

    public Suspect(string name, string occupation, string relationshipToVictim)
    {
        Id = Guid.NewGuid();
        Name = Require(name, nameof(name));
        Occupation = Require(occupation, nameof(occupation));
        Relationship = Require(relationshipToVictim, nameof(relationshipToVictim));
    }

    public Guid Id { get; private set; }
    public Guid CaseId { get; private set; }
    public string Name { get; private set; }
    public string Occupation { get; private set; }
    public string Relationship { get; private set; }

    private static string Require(string v, string field) =>
        string.IsNullOrWhiteSpace(v) ? throw new Exceptions.DomainException($"{field} is required.") : v.Trim();
}
