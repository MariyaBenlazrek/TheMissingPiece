using System.Security.Claims;
using InvestigationService.Api.Contracts;
using InvestigationService.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvestigationService.Api.Controllers;

[ApiController]
[Route("api/investigations")]
public sealed class InvestigationsController : ControllerBase
{
    private readonly InvestigationApplicationService _service;

    public InvestigationsController(InvestigationApplicationService service)
    {
        _service = service;
    }

    /// <summary>204 when the token subject owns the investigation. 404 otherwise. Does not load evidence.</summary>
    [HttpGet("{investigationId:guid}/access")]
    [Authorize(Policy = "investigations.read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Access(Guid investigationId)
    {
        return await _service.CallerOwnsAsync(CurrentSubject(), investigationId)
            ? NoContent()
            : NotFound();
    }

    [HttpGet("{investigationId:guid}")]
    [Authorize(Policy = "investigations.read")]
    [ProducesResponseType(typeof(InvestigationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InvestigationResponse>> Get(Guid investigationId)
    {
        return Ok(await _service.GetAsync(CurrentSubject(), investigationId));
    }

    [HttpGet]
    [Authorize(Policy = "investigations.read")]
    [ProducesResponseType(typeof(IReadOnlyList<InvestigationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<InvestigationResponse>>> GetMine()
    {
        return Ok(await _service.GetForUserAsync(CurrentSubject()));
    }

    [HttpPost]
    [Authorize(Policy = "investigations.write")]
    [ProducesResponseType(typeof(InvestigationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InvestigationResponse>> Create(CreateInvestigationRequest request)
    {
        var response = await _service.CreateAsync(CurrentSubject(), request);
        return CreatedAtAction(nameof(Get), new { investigationId = response.InvestigationId }, response);
    }

    [HttpPatch("{investigationId:guid}")]
    [Authorize(Policy = "investigations.write")]
    [ProducesResponseType(typeof(InvestigationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InvestigationResponse>> Update(
        Guid investigationId,
        UpdateInvestigationRequest request)
    {
        return Ok(await _service.UpdateAsync(CurrentSubject(), investigationId, request));
    }

    [HttpPost("{investigationId:guid}/accusation")]
    [Authorize(Policy = "investigations.write")]
    [ProducesResponseType(typeof(InvestigationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InvestigationResponse>> SubmitAccusation(
        Guid investigationId,
        SubmitAccusationRequest request)
    {
        return Ok(await _service.SubmitAccusationAsync(CurrentSubject(), investigationId, request));
    }

    private string CurrentSubject()
    {
        var subject = User.FindFirst("sub")?.Value;
        return string.IsNullOrWhiteSpace(subject)
            ? throw new UnauthorizedAccessException("The token subject is required.")
            : subject;
    }
}