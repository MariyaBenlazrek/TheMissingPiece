namespace FinalProject.Models
{
    public class CaseProgress
    {
        public Guid ProgressId { get; set; }
        public Guid InvestigationId { get; set; }
        public int EvidenceDiscoveredCount { get; set; }
        public int TotalEvidenceCount { get; set; }
        public int SuspectsInterviewedCount { get; set; }
        public int TotalSuspectsCount { get; set; }
        public int CluesFoundCount { get; set; }
        public bool? CorrectCulprit { get; set; }
        public bool? CorrectMotive { get; set; }
        public double? FinalScorePercent { get; set; }
    }
}
