namespace InvestigationService.Api.Contracts;

/// <summary>
/// Request to create a new investigation.
/// </summary>
public class CreateInvestigationRequest
{
    public Guid CaseId { get; set; }
}

/// <summary>
/// Request to update an investigation (notes, status, etc.).
/// </summary>
public class UpdateInvestigationRequest
{
    public string? Notes { get; set; }
    public string? Status { get; set; }
}

/// <summary>
/// Response containing investigation details.
/// </summary>
public class InvestigationResponse
{
    public Guid InvestigationId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid CaseId { get; set; }
    public string Status { get; set; } = null!;
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string Notes { get; set; } = string.Empty;
    public Guid? AccusedSuspectId { get; set; }
    public string? AccusedMotive { get; set; }
    public DateTimeOffset? AccusationSubmittedAt { get; set; }

    /// <summary>
    /// List of discovered evidence for this investigation (from Evidence Service).
    /// </summary>
    public IReadOnlyList<DiscoveredEvidenceInvestigationDto> DiscoveredEvidence { get; set; } = 
        new List<DiscoveredEvidenceInvestigationDto>();
}

/// <summary>
/// DTO for discovered evidence in investigation responses.
/// </summary>
public class DiscoveredEvidenceInvestigationDto
{
    public Guid DiscoveryId { get; set; }
    public Guid EvidenceId { get; set; }
    public DateTimeOffset DiscoveredAt { get; set; }
}

public class SubmitAccusationRequest
{
    public Guid SuspectId { get; set; }
    public string Motive { get; set; } = string.Empty;
}
