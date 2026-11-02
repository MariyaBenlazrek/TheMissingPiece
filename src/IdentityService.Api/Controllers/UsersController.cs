using IdentityService.Api.Auth;
using IdentityService.Api.Contracts;
using IdentityService.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController(IUserAppService users) : ControllerBase
{
    // The caller is always taken from the validated token's `sub`, never from the request.
    private string Subject => User.FindFirst("sub")!.Value;

    [HttpGet("me"), Authorize(Policy = ScopePolicies.Read)]
    [ProducesResponseType<UserResponse>(200), ProducesResponseType(404)]
    public async Task<ActionResult<UserResponse>> GetMe(CancellationToken ct) =>
        await users.GetAsync(Subject, ct) is { } u ? Ok(u) : NotFound();

    /// <summary>Creates the profile on first call (201), updates it afterwards (200).</summary>
    [HttpPut("me"), Authorize(Policy = ScopePolicies.Write)]
    [ProducesResponseType<UserResponse>(200), ProducesResponseType<UserResponse>(201), ProducesResponseType(400)]
    public async Task<ActionResult<UserResponse>> UpsertMe(UpsertProfileRequest r, CancellationToken ct)
    {
        var (user, created) = await users.UpsertAsync(Subject, r, ct);
        return created ? CreatedAtAction(nameof(GetMe), user) : Ok(user);
    }

    [HttpPut("me/preferences"), Authorize(Policy = ScopePolicies.Write)]
    public async Task<ActionResult<UserResponse>> SetPreferences(UpdatePreferencesRequest r, CancellationToken ct) =>
        await users.SetPreferencesAsync(Subject, r, ct) is { } u ? Ok(u) : NotFound();

    /// <summary>Own profile, or any profile with identity.admin. Prevents ID-swapping to read others.</summary>
    [HttpGet("{userId}"), Authorize(Policy = ScopePolicies.Read)]
    [ProducesResponseType<UserResponse>(200), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<ActionResult<UserResponse>> Get(string userId, CancellationToken ct)
    {
        if (userId != Subject && !User.HasScope(ScopePolicies.Admin)) return Forbid();
        return await users.GetAsync(userId, ct) is { } u ? Ok(u) : NotFound();
    }
}
