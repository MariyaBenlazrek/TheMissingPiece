namespace FinalProject.Models
{
    public class Investigation
    {
        public Guid InvestigationId { get; set; }
        public Guid UserId { get; set; }
        public Guid CaseId { get; set; }
        public string Status { get; set; } = "InProgress"; // InProgress | Completed
        public DateTime StartedAt { get; set; }
    }
}
