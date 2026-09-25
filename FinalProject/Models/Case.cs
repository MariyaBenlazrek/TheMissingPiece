namespace FinalProject.Models
{
    public class Case
    {
        public Guid CaseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Victim { get; set; } = string.Empty;
        public DateTime CaseDate { get; set; }
        public string Status { get; set; } = "Draft"; // Draft | Published
        public string Difficulty { get; set; } = "Normal";
    }
}
