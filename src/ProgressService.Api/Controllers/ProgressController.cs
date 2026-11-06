using ProgressService.Api.Auth;
using ProgressService.Api.Contracts;
using ProgressService.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ProgressService.Api.Controllers;

[ApiController]
[Route("api/progress")]
[Authorize]
public class ProgressController(IProgressAppService progress) : ControllerBase
{
    private string Subject => User.FindFirst("sub")!.Value;

    /// <summary>Scorecards owned by the caller. The caller id is the token subject.</summary>
    [HttpGet, Authorize(Policy = ScopePolicies.Read)]
    [ProducesResponseType<IReadOnlyList<ProgressResponse>>(200)]
    public async Task<ActionResult<IReadOnlyList<ProgressResponse>>> List(CancellationToken ct) =>
        Ok(await progress.ListAsync(Subject, ct));

    /// <summary>One scorecard. The owner or progress.admin may read it.</summary>
    [HttpGet("{investigationId:guid}"), Authorize(Policy = ScopePolicies.Read)]
    [ProducesResponseType<ProgressResponse>(200), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<ActionResult<ProgressResponse>> Get(Guid investigationId, CancellationToken ct)
    {
        var scorecard = await progress.GetAsync(investigationId, Subject, ct);
        if (scorecard is null) return NotFound();
        if (scorecard.OwnerSubject != Subject && !User.HasScope(ScopePolicies.Admin)) return Forbid();
        return Ok(scorecard);
    }

    /// <summary>Opens a scorecard. The hidden solution is stored and omitted from the response.</summary>
    [HttpPost, Authorize(Policy = ScopePolicies.Admin)]
    [ProducesResponseType<ProgressResponse>(201), ProducesResponseType(400), ProducesResponseType(409)]
    public async Task<ActionResult<ProgressResponse>> Create(CreateProgressRequest request, CancellationToken ct)
    {
        var created = await progress.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { investigationId = created.InvestigationId }, created);
    }

    /// <summary>Replaces discovered counts. Only the owning subject's write token may call this.</summary>
    [HttpPut("{investigationId:guid}/counts"), Authorize(Policy = ScopePolicies.Write)]
    [ProducesResponseType<ProgressResponse>(200), ProducesResponseType(400), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<ActionResult<ProgressResponse>> UpdateCounts(Guid investigationId, UpdateCountsRequest request, CancellationToken ct)
    {
        if (await OwnAsync(investigationId, ct) is not null and var denied) return denied;
        return await progress.RecordCountsAsync(investigationId, request, ct) is { } updated ? Ok(updated) : NotFound();
    }

    /// <summary>Submits the one accusation and completes the scorecard.</summary>
    [HttpPost("{investigationId:guid}/accusation"), Authorize(Policy = ScopePolicies.Read)]
    [ProducesResponseType<ProgressResponse>(200), ProducesResponseType(400), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<ActionResult<ProgressResponse>> Accuse(Guid investigationId, AccusationRequest request, CancellationToken ct)
    {
        if (await OwnAsync(investigationId, ct) is not null and var denied) return denied;
        return await progress.AccuseAsync(investigationId, request, ct) is { } updated ? Ok(updated) : NotFound();
    }

    private async Task<ActionResult?> OwnAsync(Guid investigationId, CancellationToken ct)
    {
        var scorecard = await progress.GetAsync(investigationId, Subject, ct);
        if (scorecard is null) return NotFound();
        return scorecard.OwnerSubject == Subject ? null : Forbid();
    }
}
