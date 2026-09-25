namespace FinalProject.Models
{
    public class Accusation
    {
        public Guid AccusationId { get; set; }
        public Guid InvestigationId { get; set; }
        public Guid AccusedSuspectId { get; set; }
        public string Motive { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
    }
}
