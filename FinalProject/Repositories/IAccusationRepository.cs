using FinalProject.Models;

namespace FinalProject.Repositories
{
    public interface IAccusationRepository
    {
        Task<Accusation?> GetByInvestigationIdAsync(Guid investigationId);
    }
}
