namespace InvestigationService.Domain.Entities;
using InvestigationService.Domain.Exceptions;

/// <summary>
/// Represents a player's unique investigation progress through a shared case.
/// </summary>
public class Investigation
{
    public Guid InvestigationId { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public Guid CaseId { get; private set; }
    public InvestigationStatus Status { get; private set; } = InvestigationStatus.InProgress;
    public DateTime StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string Notes { get; set; } = string.Empty;

    // Concurrency token
    public int Version { get; private set; } = 0;

    // Accusation fields
    public Guid? AccusedSuspectId { get; private set; }
    public string? AccusedMotive { get; private set; }
    public DateTimeOffset? AccusationSubmittedAt { get; private set; }

    /// <summary>
    /// Factory method to create a new investigation.
    /// </summary>
    public static Investigation Create(string userId, Guid caseId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User id is required.", nameof(userId));

        return new Investigation
        {
            InvestigationId = Guid.NewGuid(),
            UserId = userId.Trim(),
            CaseId = caseId,
            Status = InvestigationStatus.InProgress,
            StartedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Mark the investigation as completed.
    /// </summary>
    public void Complete()
    {
        if (Status == InvestigationStatus.Completed)
            throw new AlreadyCompletedException("Investigation is already completed");

        Status = InvestigationStatus.Completed;
        CompletedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Apply a notes and/or completion update and advance the concurrency version once.
    /// </summary>
    public void ApplyUpdate(string? notes, bool complete)
    {
        if (complete)
            Complete();

        if (notes is not null)
            Notes = notes;

        Version++;
    }

    /// <summary>
    /// Submit an accusation for this investigation.
    /// </summary>
    public void SubmitAccusation(Guid suspectId, string motive, DateTimeOffset now)
    {
        // Check if already accused first
        if (AccusedSuspectId.HasValue)
            throw new AlreadyAccusedException("Investigation already has an accusation");

        // Check status
        if (Status != InvestigationStatus.InProgress)
            throw new NotInProgressException("Investigation must be in progress");

        // Check suspect ID
        if (suspectId == Guid.Empty)
            throw new InvalidSuspectIdException("Suspect ID cannot be empty");

        // Validate and trim motive
        motive = motive?.Trim() ?? "";
        if (motive.Length < 3 || motive.Length > 500)
            throw new InvalidMotiveException("Motive must be between 3 and 500 characters");

        AccusedSuspectId = suspectId;
        AccusedMotive = motive;
        AccusationSubmittedAt = now;
        Status = InvestigationStatus.Completed;
        Version++;
    }
}

public enum InvestigationStatus
{
    InProgress,
    Completed,
    Abandoned
}
