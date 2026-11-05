using System.ComponentModel.DataAnnotations;
using ProgressService.Domain.Enums;

namespace ProgressService.Api.Contracts;

public record CreateProgressRequest(
    Guid InvestigationId,
    [Required, StringLength(200)] string OwnerSubject,
    [Range(1, int.MaxValue)] int TotalEvidence,
    [Range(1, int.MaxValue)] int TotalSuspects,
    [Range(1, int.MaxValue)] int TotalClues,
    [Required, StringLength(200)] string Culprit,
    [Required, StringLength(200)] string Motive);

public record UpdateCountsRequest(
    [Range(0, int.MaxValue)] int EvidenceDiscovered,
    [Range(0, int.MaxValue)] int SuspectsInterviewed,
    [Range(0, int.MaxValue)] int CluesFound);

public record AccusationRequest(
    [Required, StringLength(200)] string Culprit,
    [Required, StringLength(200)] string Motive);

/// <summary>Public scorecard. The hidden culprit and motive are never included.</summary>
public record ProgressResponse(
    Guid Id,
    Guid InvestigationId,
    string OwnerSubject,
    int TotalEvidence,
    int TotalSuspects,
    int TotalClues,
    int EvidenceDiscovered,
    int SuspectsInterviewed,
    int CluesFound,
    string? AccusedCulprit,
    string? AccusedMotive,
    ProgressStatus Status,
    int DiscoveryPercent,
    int? FinalScorePercent);
