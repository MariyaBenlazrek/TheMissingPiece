namespace EvidenceService.Domain.Entities;

public sealed class Clue
{
    public Guid ClueId { get; private set; }
    public Guid CaseId { get; private set; }
    public Guid? RequiredEvidenceId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    private Clue() { }

    public static Clue Create(
        Guid caseId,
        string name,
        string description,
        Guid? requiredEvidenceId = null)
    {
        if (caseId == Guid.Empty)
            throw new ArgumentException("Case ID is required.", nameof(caseId));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Clue name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Clue description is required.", nameof(description));
        if (requiredEvidenceId == Guid.Empty)
            throw new ArgumentException("Required evidence ID must be valid.", nameof(requiredEvidenceId));

        return new Clue
        {
            ClueId = Guid.NewGuid(),
            CaseId = caseId,
            RequiredEvidenceId = requiredEvidenceId,
            Name = name.Trim(),
            Description = description.Trim()
        };
    }
}
