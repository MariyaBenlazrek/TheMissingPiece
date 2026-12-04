using CaseService.Api.Auth;
using CaseService.Api.Contracts;
using CaseService.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CaseService.Api.Controllers;

[ApiController]
[Route("api/cases")]
[Authorize]
public class CasesController(ICaseAppService cases) : ControllerBase
{
    /// <summary>Players see published cases; holders of cases.write also see drafts.</summary>
    [HttpGet, Authorize(Policy = ScopePolicies.Read)]
    public async Task<ActionResult<IReadOnlyList<CaseSummaryResponse>>> List(CancellationToken ct) =>
        Ok(await cases.ListAsync(User.HasScope(ScopePolicies.Write), ct));

    /// <summary>
    /// Hidden solution for the Progress service. Requires a validated access token with the service-only
    /// cases.solution scope, which the identity provider issues to the Progress client through client credentials.
    /// </summary>
    [HttpGet("{id:guid}/solution"), Authorize(Policy = ScopePolicies.Solution)]
    [ProducesResponseType<CaseSolutionResponse>(200), ProducesResponseType(401), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<ActionResult<CaseSolutionResponse>> Solution(Guid id, CancellationToken ct) =>
        OrMissing(await cases.GetSolutionAsync(id, ct));

    [HttpGet("{id:guid}"), Authorize(Policy = ScopePolicies.Read)]
    [ProducesResponseType<CaseDetailResponse>(200), ProducesResponseType(404)]
    public async Task<ActionResult<CaseDetailResponse>> Get(Guid id, CancellationToken ct) =>
        OrNotFound(await cases.GetAsync(id, User.HasScope(ScopePolicies.Write), ct));

    [HttpPost, Authorize(Policy = ScopePolicies.Write)]
    [ProducesResponseType<CaseDetailResponse>(201), ProducesResponseType(400)]
    public async Task<ActionResult<CaseDetailResponse>> Create(CreateCaseRequest r, CancellationToken ct)
    {
        var created = await cases.CreateAsync(r, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPost("{id:guid}/suspects"), Authorize(Policy = ScopePolicies.Write)]
    public async Task<ActionResult<CaseDetailResponse>> AddSuspect(Guid id, AddSuspectRequest r, CancellationToken ct) =>
        OrNotFound(await cases.AddSuspectAsync(id, r, ct));

    [HttpPost("{id:guid}/locations"), Authorize(Policy = ScopePolicies.Write)]
    public async Task<ActionResult<CaseDetailResponse>> AddLocation(Guid id, AddLocationRequest r, CancellationToken ct) =>
        OrNotFound(await cases.AddLocationAsync(id, r, ct));

    [HttpPost("{id:guid}/publish"), Authorize(Policy = ScopePolicies.Write)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<CaseDetailResponse>> Publish(Guid id, CancellationToken ct) =>
        OrNotFound(await cases.SetPublishedAsync(id, true, ct));

    [HttpPost("{id:guid}/unpublish"), Authorize(Policy = ScopePolicies.Write)]
    public async Task<ActionResult<CaseDetailResponse>> Unpublish(Guid id, CancellationToken ct) =>
        OrNotFound(await cases.SetPublishedAsync(id, false, ct));

    private ActionResult<CaseDetailResponse> OrNotFound(CaseDetailResponse? r) => r is null ? NotFound() : Ok(r);
    private ActionResult<CaseSolutionResponse> OrMissing(CaseSolutionResponse? r) => r is null ? NotFound() : Ok(r);
}
