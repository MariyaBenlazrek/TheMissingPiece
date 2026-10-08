using FinalProject.Models;

namespace FinalProject.Repositories
{
    public interface IInvestigationRepository
    {
        Task<Investigation?> GetByIdAsync(Guid investigationId);
        Task<IEnumerable<Investigation>> GetByUserIdAsync(Guid userId);
        Task<Investigation?> GetByUserAndCaseAsync(Guid userId, Guid caseId);
    }
}
