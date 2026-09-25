namespace FinalProject.Models
{
    public sealed class Suspect
    {
        public Guid SuspectId { get; set; }
        public Guid CaseId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Occupation { get; set; } = string.Empty;
        public string RelationshipToVictim { get; set; } = string.Empty;
    }
}
