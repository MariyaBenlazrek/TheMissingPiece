namespace FinalProject.Models
{
    public class Note
    {
        public Guid NoteId { get; set; }
        public Guid InvestigationId { get; set; }
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
