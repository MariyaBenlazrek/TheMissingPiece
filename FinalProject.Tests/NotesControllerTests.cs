using FinalProject.Controllers;
using FinalProject.Models;
using FinalProject.Repositories;
using FinalProject.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace FinalProject.Tests
{
    public class NotesControllerTests
    {
        private static readonly Guid SeededInvestigationId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        private static readonly Guid UnknownInvestigationId = Guid.Parse("00000000-0000-0000-0000-000000000099");

        [Fact]
        public async Task CreateReturnsOkWithCreatedNoteAndGetReturnsIt()
        {
            var investigationRepository = new InMemoryInvestigationRepository();
            var noteRepository = new InMemoryNoteRepository();
            var service = new NoteService(investigationRepository, noteRepository);
            var controller = new NotesController(service);

            var createResult = await controller.Create(SeededInvestigationId, new CreateNoteRequest { Content = "Field note" });
            var okResult = Assert.IsType<OkObjectResult>(createResult);
            var note = Assert.IsType<Note>(okResult.Value);
            var listingResult = await controller.Get(SeededInvestigationId);
            var listingOkResult = Assert.IsType<OkObjectResult>(listingResult.Result);
            var notes = Assert.IsAssignableFrom<IEnumerable<Note>>(listingOkResult.Value);

            Assert.Equal(200, okResult.StatusCode ?? 200);
            Assert.NotEqual(Guid.Empty, note.NoteId);
            Assert.Equal(SeededInvestigationId, note.InvestigationId);
            Assert.Equal("Field note", note.Content);
            Assert.NotEqual(default, note.CreatedAt);
            Assert.NotNull(notes);
            Assert.Single(notes);
            Assert.Same(note, notes.Single());
        }

        [Fact]
        public async Task CreateReturnsNotFoundForUnknownInvestigation()
        {
            var investigationRepository = new InMemoryInvestigationRepository();
            var noteRepository = new InMemoryNoteRepository();
            var service = new NoteService(investigationRepository, noteRepository);
            var controller = new NotesController(service);

            var result = await controller.Create(UnknownInvestigationId, new CreateNoteRequest { Content = "Field note" });

            Assert.IsType<NotFoundResult>(result);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CreateReturnsBadRequestForInvalidContent(string? content)
        {
            var investigationRepository = new InMemoryInvestigationRepository();
            var noteRepository = new InMemoryNoteRepository();
            var service = new NoteService(investigationRepository, noteRepository);
            var controller = new NotesController(service);

            var result = await controller.Create(SeededInvestigationId, new CreateNoteRequest { Content = content });

            Assert.IsType<BadRequestResult>(result);
        }
        [Fact]
        public async Task GetReturnsNotFoundForUnknownInvestigation()
        {
            var controller = new NotesController(
                new NoteService(new InMemoryInvestigationRepository(), new InMemoryNoteRepository()));

            var result = await controller.Get(UnknownInvestigationId);

            Assert.IsType<NotFoundResult>(result.Result);
        }
    }
}
