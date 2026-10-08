using FinalProject.Models;

namespace FinalProject.Repositories
{
    public class InMemoryNoteRepository : INoteRepository
    {
        private readonly List<Note> notes = new();
        private readonly object sync = new();

        public Task<Note> AddAsync(Note note)
        {
            lock (sync)
            {
                notes.Add(note);
            }
            return Task.FromResult(note);
        }

        public Task<IEnumerable<Note>> GetByInvestigationIdAsync(Guid investigationId)
        {
            lock (sync)
            {
                return Task.FromResult<IEnumerable<Note>>(
                    notes.Where(note => note.InvestigationId == investigationId).ToList());
            }
        }
    }
}