using FinalProject.Models;

namespace FinalProject.Repositories
{
    public interface ILocationRepository
    {
        Task<IEnumerable<Location>> GetByCaseIdAsync(Guid caseId);

    }
}
