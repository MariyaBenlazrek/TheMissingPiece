using FinalProject.Models;
using FinalProject.Repositories;

namespace FinalProject.Services
{
    public class NoteService : INoteService
    {
        private readonly IInvestigationRepository investigationRepository;
        private readonly INoteRepository noteRepository;

        public NoteService(IInvestigationRepository investigationRepository, INoteRepository noteRepository)
        {
            this.investigationRepository = investigationRepository;
            this.noteRepository = noteRepository;
        }

        public async Task<NoteCreationResult> CreateAsync(Guid investigationId, string? content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return new NoteCreationResult(NoteCreationStatus.InvalidContent, null);
            }

            var investigation = await investigationRepository.GetByIdAsync(investigationId);
            if (investigation is null)
            {
                return new NoteCreationResult(NoteCreationStatus.InvestigationNotFound, null);
            }

            var note = new Note
            {
                NoteId = Guid.NewGuid(),
                InvestigationId = investigationId,
                Content = content,
                CreatedAt = DateTime.UtcNow
            };

            var storedNote = await noteRepository.AddAsync(note);
            return new NoteCreationResult(NoteCreationStatus.Success, storedNote);
        }

        public async Task<IEnumerable<Note>?> GetByInvestigationIdAsync(Guid investigationId)
        {
            var investigation = await investigationRepository.GetByIdAsync(investigationId);
            if (investigation is null)
            {
                return null;
            }

            return await noteRepository.GetByInvestigationIdAsync(investigationId);
        }
    }
}
