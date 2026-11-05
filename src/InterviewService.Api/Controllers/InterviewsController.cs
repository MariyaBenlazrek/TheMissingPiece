using InterviewService.Api.Auth;
using InterviewService.Api.Contracts;
using InterviewService.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InterviewService.Api.Controllers;

[ApiController]
[Route("api/interviews")]
[Authorize]
public class InterviewsController(IInterviewAppService interviews) : ControllerBase
{
    private string Subject => User.FindFirst("sub")!.Value;

    /// <summary>Sessions owned by the caller for one investigation.</summary>
    [HttpGet, Authorize(Policy = ScopePolicies.Read)]
    [ProducesResponseType<IReadOnlyList<InterviewResponse>>(200), ProducesResponseType(400)]
    public async Task<ActionResult<IReadOnlyList<InterviewResponse>>> List([FromQuery] Guid investigationId, CancellationToken ct)
    {
        if (investigationId == Guid.Empty) return BadRequest();
        return Ok(await interviews.ListAsync(Subject, investigationId, ct));
    }

    /// <summary>One session. Only the owner may read it.</summary>
    [HttpGet("{id:guid}"), Authorize(Policy = ScopePolicies.Read)]
    [ProducesResponseType<InterviewResponse>(200), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<ActionResult<InterviewResponse>> Get(Guid id, CancellationToken ct)
    {
        var session = await interviews.GetAsync(id, ct);
        if (session is null) return NotFound();
        if (session.OwnerSubject != Subject) return Forbid();
        return Ok(session);
    }

    /// <summary>Opens an interview. The owner is the token subject.</summary>
    [HttpPost, Authorize(Policy = ScopePolicies.Write)]
    [ProducesResponseType<InterviewResponse>(201), ProducesResponseType(400), ProducesResponseType(409), ProducesResponseType(502)]
    public async Task<ActionResult<InterviewResponse>> Start(StartInterviewRequest request, CancellationToken ct)
    {
        var created = await interviews.StartAsync(Subject, request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Stores the player line, then the suspect reply. A bot failure leaves the player line stored.</summary>
    [HttpPost("{id:guid}/messages"), Authorize(Policy = ScopePolicies.Write)]
    [ProducesResponseType<InterviewResponse>(200), ProducesResponseType(400), ProducesResponseType(403), ProducesResponseType(404), ProducesResponseType(502)]
    public async Task<ActionResult<InterviewResponse>> Send(Guid id, SendMessageRequest request, CancellationToken ct)
    {
        if (await OwnAsync(id, ct) is not null and var denied) return denied;
        return await interviews.SendAsync(id, request, ct) is { } updated ? Ok(updated) : NotFound();
    }

    /// <summary>Completes the interview. A second call is rejected.</summary>
    [HttpPost("{id:guid}/complete"), Authorize(Policy = ScopePolicies.Write)]
    [ProducesResponseType<InterviewResponse>(200), ProducesResponseType(400), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<ActionResult<InterviewResponse>> Complete(Guid id, CancellationToken ct)
    {
        if (await OwnAsync(id, ct) is not null and var denied) return denied;
        return await interviews.CompleteAsync(id, ct) is { } updated ? Ok(updated) : NotFound();
    }

    private async Task<ActionResult?> OwnAsync(Guid id, CancellationToken ct)
    {
        var session = await interviews.GetAsync(id, ct);
        if (session is null) return NotFound();
        return session.OwnerSubject == Subject ? null : Forbid();
    }
}
