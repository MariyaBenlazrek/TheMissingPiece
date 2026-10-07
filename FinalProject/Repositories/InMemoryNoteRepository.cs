using FinalProject.Models;

namespace FinalProject.Repositories
{
    public class InMemoryNoteRepository : INoteRepository
    {
        private readonly List<Note> notes = new();

        public Task<Note> AddAsync(Note note)
        {
            notes.Add(note);
            return Task.FromResult(note);
        }

        public Task<IEnumerable<Note>> GetByInvestigationIdAsync(Guid investigationId)
        {
            return Task.FromResult<IEnumerable<Note>>(notes.Where(note => note.InvestigationId == investigationId).ToList());
        }
    }
}
