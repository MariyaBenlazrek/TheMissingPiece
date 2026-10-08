using FinalProject.Models;
using FinalProject.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinalProject.Controllers
{
    [ApiController]
    [Route("api/investigations/{investigationId:guid}/notes")]
    public class NotesController : ControllerBase
    {
        private readonly INoteService noteService;

        public NotesController(INoteService noteService)
        {
            this.noteService = noteService;
        }

        [HttpPost]
        public async Task<IActionResult> Create(Guid investigationId, [FromBody] CreateNoteRequest request)
        {
            var result = await noteService.CreateAsync(investigationId, request.Content);

            return result.Status switch
            {
                NoteCreationStatus.InvalidContent => BadRequest(),
                NoteCreationStatus.InvestigationNotFound => NotFound(),
                NoteCreationStatus.Success => Ok(result.Note),
                _ => BadRequest()
            };
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Note>>> Get(Guid investigationId)
        {
            var notes = await noteService.GetByInvestigationIdAsync(investigationId);
            if (notes is null)
            {
                return NotFound();
            }

            return Ok(notes);
        }
    }

    public class CreateNoteRequest
    {
        public string? Content { get; set; }
    }
}
