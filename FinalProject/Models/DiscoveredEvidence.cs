namespace FinalProject.Models
{
    public class DiscoveredEvidence
    {
        public Guid Id { get; set; }
        public Guid InvestigationId { get; set; }
        public Guid EvidenceId { get; set; }
        public DateTime DiscoveredAt { get; set; }
    }
}
