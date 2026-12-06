namespace TheMissingPiece.Contracts;

/// <summary>Evidence discovery as returned by Evidence and read by Investigation.</summary>
public sealed class DiscoveredEvidenceResponse
{
    public Guid DiscoveryId { get; set; }
    public Guid InvestigationId { get; set; }
    public Guid EvidenceId { get; set; }
    public DateTimeOffset DiscoveredAt { get; set; }
}

/// <summary>Hidden case solution as returned by Case and read by Progress.</summary>
public record CaseSolutionResponse(string Solution, IReadOnlyList<string> SuspectNames);
