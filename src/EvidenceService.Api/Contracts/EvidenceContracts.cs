namespace EvidenceService.Api.Contracts;

public sealed class EvidenceResponse
{
    public Guid EvidenceId { get; set; }
    public Guid CaseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string LocationFound { get; set; } = string.Empty;
    public bool IsImportant { get; set; }
    public IReadOnlyList<Guid> RequiredEvidenceIds { get; set; } = [];
}

public sealed class ClueResponse
{
    public Guid ClueId { get; set; }
    public Guid CaseId { get; set; }
    public Guid? RequiredEvidenceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public sealed class DiscoveredEvidenceResponse
{
    public Guid DiscoveryId { get; set; }
    public Guid InvestigationId { get; set; }
    public Guid EvidenceId { get; set; }
    public DateTimeOffset DiscoveredAt { get; set; }
}

public sealed class CreateEvidenceRequest
{
    public Guid CaseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string LocationFound { get; set; } = string.Empty;
    public bool IsImportant { get; set; }
}

public sealed class CreateClueRequest
{
    public Guid CaseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid? RequiredEvidenceId { get; set; }
}

public sealed class RecordEvidenceDiscoveryRequest
{
    public Guid InvestigationId { get; set; }
    public Guid EvidenceId { get; set; }
}
