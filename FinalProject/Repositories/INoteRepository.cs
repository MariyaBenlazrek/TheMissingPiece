using FinalProject.Models;

namespace FinalProject.Repositories
{
    public interface INoteRepository
    {
        Task<IEnumerable<Note>> GetByInvestigationIdAsync(Guid investigationId);
    }
}
