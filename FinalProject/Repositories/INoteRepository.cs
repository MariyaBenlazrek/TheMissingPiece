using FinalProject.Models;

namespace FinalProject.Repositories
{
    public interface INoteRepository
    {
        Task<Note> AddAsync(Note note);
        Task<IEnumerable<Note>> GetByInvestigationIdAsync(Guid investigationId);
    }
}
