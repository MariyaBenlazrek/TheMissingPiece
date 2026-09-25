using FinalProject.Models;
namespace FinalProject.Repositories
{
    public interface ICaseRepository
    {
        Task<IEnumerable<Case>> GetPublishedCasesAsync();
    }
}
