using ProgressService.Domain.Enums;
using ProgressService.Domain.Exceptions;

namespace ProgressService.Domain.Entities;

public class InvestigationProgress
{
    private InvestigationProgress()
    {
        OwnerSubject = Culprit = Motive = string.Empty;
    }

    public InvestigationProgress(
        Guid investigationId, string ownerSubject,
        int totalEvidence, int totalSuspects, int totalClues,
        string culprit, string motive)
    {
        if (investigationId == Guid.Empty) throw new DomainException("investigationId is required.");
        Id = Guid.NewGuid();
        InvestigationId = investigationId;
        OwnerSubject = Require(ownerSubject, nameof(ownerSubject));
        TotalEvidence = RequireTotal(totalEvidence, nameof(totalEvidence));
        TotalSuspects = RequireTotal(totalSuspects, nameof(totalSuspects));
        TotalClues = RequireTotal(totalClues, nameof(totalClues));
        Culprit = Require(culprit, nameof(culprit));
        Motive = Require(motive, nameof(motive));
        Status = ProgressStatus.InProgress;
    }

    public Guid Id { get; private set; }
    public Guid InvestigationId { get; private set; }
    public string OwnerSubject { get; private set; }
    public int TotalEvidence { get; private set; }
    public int TotalSuspects { get; private set; }
    public int TotalClues { get; private set; }
    public int EvidenceDiscovered { get; private set; }
    public int SuspectsInterviewed { get; private set; }
    public int CluesFound { get; private set; }
    /// <summary>Hidden solution. API responses must not include it.</summary>
    public string Culprit { get; private set; }
    /// <summary>Hidden solution. API responses must not include it.</summary>
    public string Motive { get; private set; }
    public string? AccusedCulprit { get; private set; }
    public string? AccusedMotive { get; private set; }
    public ProgressStatus Status { get; private set; }

    public void RecordCounts(int evidenceDiscovered, int suspectsInterviewed, int cluesFound)
    {
        if (Status == ProgressStatus.Completed) throw new DomainException("Counts cannot change after the scorecard is completed.");
        EvidenceDiscovered = RequireCount(evidenceDiscovered, TotalEvidence, nameof(evidenceDiscovered));
        SuspectsInterviewed = RequireCount(suspectsInterviewed, TotalSuspects, nameof(suspectsInterviewed));
        CluesFound = RequireCount(cluesFound, TotalClues, nameof(cluesFound));
    }

    public void SubmitAccusation(string culprit, string motive)
    {
        if (Status == ProgressStatus.Completed) throw new DomainException("An accusation was already submitted.");
        AccusedCulprit = Require(culprit, nameof(culprit));
        AccusedMotive = Require(motive, nameof(motive));
        Status = ProgressStatus.Completed;
    }

    private static string Require(string value, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw new DomainException($"{field} is required.") : value.Trim();

    private static int RequireTotal(int value, string field) =>
        value < 1 ? throw new DomainException($"{field} must be at least 1.") : value;

    private static int RequireCount(int value, int total, string field) =>
        value < 0 || value > total ? throw new DomainException($"{field} must be from 0 through {total}.") : value;
}
