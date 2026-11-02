namespace CaseService.Domain.Entities;

public class Location
{
    private Location() { Name = Description = string.Empty; }

    public Location(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new Exceptions.DomainException("name is required.");
        Id = Guid.NewGuid();
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
    }

    public Guid Id { get; private set; }
    public Guid CaseId { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
}
