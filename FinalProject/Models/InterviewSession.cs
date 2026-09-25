namespace FinalProject.Models
{
    public class InterviewSession
    {
        public Guid InterviewSessionId { get; set; }
        public Guid InvestigationId { get; set; }
        public Guid SuspectId { get; set; }
        public string Status { get; set; } = "InProgress"; // InProgress | Completed
        public string TranscriptSummary { get; set; } = string.Empty;
        public DateTime StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
