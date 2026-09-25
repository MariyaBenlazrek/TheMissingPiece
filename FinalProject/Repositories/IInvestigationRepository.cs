using FinalProject.Models;

namespace FinalProject.Repositories
{
    public interface IInvestigationRepository
    {
        Task<IEnumerable<Investigation>> GetByUserIdAsync(Guid userId);
        Task<Investigation?> GetByUserAndCaseAsync(Guid userId, Guid caseId);
    }
}
