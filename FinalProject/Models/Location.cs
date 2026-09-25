namespace FinalProject.Models
{
    public sealed class Location
    {
        public Guid LocationId { get; set; }
        public Guid CaseId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
}
