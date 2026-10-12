using FinalProject.Models;

namespace FinalProject.Services
{
    public interface INoteService
    {
        Task<NoteCreationResult> CreateAsync(Guid investigationId, string? content);
        Task<IEnumerable<Note>?> GetByInvestigationIdAsync(Guid investigationId);
    }

    public enum NoteCreationStatus
    {
        Success,
        InvalidContent,
        InvestigationNotFound
    }

    public class NoteCreationResult
    {
        public NoteCreationStatus Status { get; }
        public Note? Note { get; }

        public NoteCreationResult(NoteCreationStatus status, Note? note)
        {
            Status = status;
            Note = note;
        }
    }
}
