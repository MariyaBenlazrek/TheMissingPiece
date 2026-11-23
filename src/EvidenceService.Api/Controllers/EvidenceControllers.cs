using System.Security.Claims;
using EvidenceService.Api.Contracts;
using EvidenceService.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EvidenceService.Api.Controllers;

[ApiController]
[Route("api/evidence")]
public sealed class EvidenceController : ControllerBase
{
    private readonly EvidenceApplicationService _service;

    public EvidenceController(EvidenceApplicationService service)
    {
        _service = service;
    }

    [HttpGet("{evidenceId:guid}")]
    [Authorize(Policy = "evidence.read")]
    [ProducesResponseType(typeof(EvidenceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EvidenceResponse>> GetEvidence(Guid evidenceId)
    {
        return Ok(await _service.GetEvidenceAsync(evidenceId));
    }

    [HttpGet("case/{caseId:guid}")]
    [Authorize(Policy = "evidence.read")]
    [ProducesResponseType(typeof(IReadOnlyList<EvidenceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<EvidenceResponse>>> GetEvidenceByCase(Guid caseId)
    {
        return Ok(await _service.GetEvidenceByCaseAsync(caseId));
    }

    [HttpPost]
    [Authorize(Policy = "evidence.write")]
    [ProducesResponseType(typeof(EvidenceResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EvidenceResponse>> CreateEvidence(CreateEvidenceRequest request)
    {
        var response = await _service.CreateEvidenceAsync(request);
        return CreatedAtAction(nameof(GetEvidence), new { evidenceId = response.EvidenceId }, response);
    }
}

[ApiController]
[Route("api/clues")]
public sealed class ClueController : ControllerBase
{
    private readonly EvidenceApplicationService _service;

    public ClueController(EvidenceApplicationService service)
    {
        _service = service;
    }

    [HttpGet("{clueId:guid}")]
    [Authorize(Policy = "evidence.read")]
    [ProducesResponseType(typeof(ClueResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClueResponse>> GetClue(Guid clueId)
    {
        return Ok(await _service.GetClueAsync(clueId));
    }

    [HttpGet("case/{caseId:guid}")]
    [Authorize(Policy = "evidence.read")]
    [ProducesResponseType(typeof(IReadOnlyList<ClueResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<ClueResponse>>> GetCluesByCase(Guid caseId)
    {
        return Ok(await _service.GetCluesByCaseAsync(caseId));
    }

    [HttpPost]
    [Authorize(Policy = "evidence.write")]
    [ProducesResponseType(typeof(ClueResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClueResponse>> CreateClue(CreateClueRequest request)
    {
        var response = await _service.CreateClueAsync(request);
        return CreatedAtAction(nameof(GetClue), new { clueId = response.ClueId }, response);
    }
}

[ApiController]
[Route("api/discoveries")]
public sealed class DiscoveryController : ControllerBase
{
    private readonly EvidenceApplicationService _service;
    private readonly IInvestigationAccess _access;

    public DiscoveryController(EvidenceApplicationService service, IInvestigationAccess access)
    {
        _service = service;
        _access = access;
    }

    [HttpGet("investigation/{investigationId:guid}")]
    [Authorize(Policy = "evidence.read")]
    [ProducesResponseType(typeof(IReadOnlyList<DiscoveredEvidenceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<DiscoveredEvidenceResponse>>> GetDiscoveries(
        Guid investigationId, CancellationToken cancellationToken)
    {
        if (MissingSubject()) return Unauthorized();
        if (!await _access.OwnsAsync(investigationId, cancellationToken)) return NotFound();
        return Ok(await _service.GetDiscoveriesAsync(investigationId));
    }

    [HttpPost]
    [Authorize(Policy = "evidence.write")]
    [ProducesResponseType(typeof(DiscoveredEvidenceResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DiscoveredEvidenceResponse>> RecordDiscovery(
        RecordEvidenceDiscoveryRequest request, CancellationToken cancellationToken)
    {
        if (MissingSubject()) return Unauthorized();
        if (!await _access.OwnsAsync(request.InvestigationId, cancellationToken)) return NotFound();
        var response = await _service.RecordDiscoveryAsync(request);
        return CreatedAtAction(nameof(GetDiscoveries), new { investigationId = request.InvestigationId }, response);
    }

    // The caller is the token subject. The investigation id in the request is not an identity.
    private bool MissingSubject() => string.IsNullOrWhiteSpace(User.FindFirst("sub")?.Value);
}
