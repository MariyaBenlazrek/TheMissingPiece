using FinalProject.Models;

namespace FinalProject.Repositories
{
    public interface ISuspectRepository
    {
        Task<IEnumerable<Suspect>> GetByCaseIdAsync(Guid caseId);
    }
}
