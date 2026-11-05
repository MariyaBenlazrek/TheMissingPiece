namespace EvidenceService.Domain.Entities;

public sealed class Evidence
{
    public Guid EvidenceId { get; private set; }
    public Guid CaseId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string LocationFound { get; private set; } = string.Empty;
    public bool IsImportant { get; private set; }

    private Evidence() { }

    public static Evidence Create(
        Guid caseId,
        string name,
        string description,
        string locationFound,
        bool isImportant)
    {
        if (caseId == Guid.Empty)
            throw new ArgumentException("Case ID is required.", nameof(caseId));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Evidence name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Evidence description is required.", nameof(description));
        if (string.IsNullOrWhiteSpace(locationFound))
            throw new ArgumentException("Evidence location is required.", nameof(locationFound));

        return new Evidence
        {
            EvidenceId = Guid.NewGuid(),
            CaseId = caseId,
            Name = name.Trim(),
            Description = description.Trim(),
            LocationFound = locationFound.Trim(),
            IsImportant = isImportant
        };
    }
}
