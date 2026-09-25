using FinalProject.Models;

namespace FinalProject.Repositories
{
    public interface IDiscoveredEvidence
    {
        Task<IEnumerable<DiscoveredEvidence>> GetByInvestigationIdAsync(Guid investigationId);
    }
}
