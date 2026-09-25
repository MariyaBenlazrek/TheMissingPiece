using FinalProject.Models;

namespace FinalProject.Repositories
{
    public interface IInterviewSessionRepository
    {
        Task<IEnumerable<InterviewSession>> GetByInvestigationIdAsync(Guid investigationId);
        Task<InterviewSession?> GetActiveSessionAsync(Guid investigationId, Guid suspectId);
    }
}
