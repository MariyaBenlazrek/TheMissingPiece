using FinalProject.Models;

namespace FinalProject.Repositories
{
    public interface IProgressRepository
    {
        Task<CaseProgress?> GetByInvestigationIdAsync(Guid investigationId);
    }
}
