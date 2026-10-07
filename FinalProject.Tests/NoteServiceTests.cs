using FinalProject.Repositories;
using FinalProject.Services;
using Xunit;

namespace FinalProject.Tests
{
    public class NoteServiceTests
    {
        private static readonly Guid SeededInvestigationId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        private static readonly Guid UnknownInvestigationId = Guid.Parse("00000000-0000-0000-0000-000000000099");

        [Fact]
        public async Task CreateAsyncCreatesNoteAndListingReturnsIt()
        {
            var investigationRepository = new InMemoryInvestigationRepository();
            var noteRepository = new InMemoryNoteRepository();
            var service = new NoteService(investigationRepository, noteRepository);
            var before = DateTime.UtcNow;

            var result = await service.CreateAsync(SeededInvestigationId, "Interview note");
            var after = DateTime.UtcNow;
            var notes = await service.GetByInvestigationIdAsync(SeededInvestigationId);

            Assert.Equal(NoteCreationStatus.Success, result.Status);
            Assert.NotNull(result.Note);
            Assert.NotEqual(Guid.Empty, result.Note.NoteId);
            Assert.Equal(SeededInvestigationId, result.Note.InvestigationId);
            Assert.Equal("Interview note", result.Note.Content);
            Assert.InRange(result.Note.CreatedAt, before, after);
            Assert.Single(notes);
            Assert.Same(result.Note, notes.Single());
        }

        [Fact]
        public async Task CreateAsyncReturnsNotFoundForUnknownInvestigation()
        {
            var investigationRepository = new InMemoryInvestigationRepository();
            var noteRepository = new InMemoryNoteRepository();
            var service = new NoteService(investigationRepository, noteRepository);

            var result = await service.CreateAsync(UnknownInvestigationId, "Interview note");

            Assert.Equal(NoteCreationStatus.InvestigationNotFound, result.Status);
            Assert.Null(result.Note);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CreateAsyncReturnsInvalidContent(string? content)
        {
            var investigationRepository = new InMemoryInvestigationRepository();
            var noteRepository = new InMemoryNoteRepository();
            var service = new NoteService(investigationRepository, noteRepository);

            var result = await service.CreateAsync(SeededInvestigationId, content);

            Assert.Equal(NoteCreationStatus.InvalidContent, result.Status);
            Assert.Null(result.Note);
        }
    }
}
