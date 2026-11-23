using IdentityService.Api.Auth;
using IdentityService.Api.Contracts;
using IdentityService.Api.Services;
using IdentityService.Domain.Services;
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

    /// <summary>Replaces the caller's own picture (PNG or JPEG, 2 MB max). There is no user id in the route, so nobody can replace someone else's.</summary>
    [HttpPut("me/picture"), Authorize(Policy = ScopePolicies.Write)]
    [RequestSizeLimit(ProfilePictureRules.MaxBytes + 64 * 1024)] // the extra covers multipart framing
    [ProducesResponseType<UserResponse>(200), ProducesResponseType(400), ProducesResponseType(404), ProducesResponseType(503)]
    public async Task<ActionResult<UserResponse>> SetPicture(IFormFile file, CancellationToken ct)
    {
        ProfilePictureRules.RequireSize(file.Length);
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        return await users.SetPictureAsync(Subject, buffer.ToArray(), file.ContentType, ct) is { } u ? Ok(u) : NotFound();
    }

    [HttpGet("me/picture"), Authorize(Policy = ScopePolicies.Read)]
    [ProducesResponseType(200), ProducesResponseType(404)]
    public Task<IActionResult> GetMyPicture(CancellationToken ct) => ServePicture(Subject, ct);

    /// <summary>Own picture, or any picture with identity.admin (same rule as the profile).</summary>
    [HttpGet("{userId}/picture"), Authorize(Policy = ScopePolicies.Read)]
    [ProducesResponseType(200), ProducesResponseType(403), ProducesResponseType(404)]
    public Task<IActionResult> GetPicture(string userId, CancellationToken ct) =>
        userId != Subject && !User.HasScope(ScopePolicies.Admin) ? Task.FromResult<IActionResult>(Forbid()) : ServePicture(userId, ct);

    private async Task<IActionResult> ServePicture(string userId, CancellationToken ct)
    {
        if (await users.OpenPictureAsync(userId, ct) is not var (content, contentType)) return NotFound();
        Response.Headers.CacheControl = "private, no-store"; // private image: never shared or cached
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(content, contentType);
    }

    /// <summary>Own profile, or any profile with identity.admin. Prevents ID-swapping to read others.</summary>
    [HttpGet("{userId}"), Authorize(Policy = ScopePolicies.Read)]
    [ProducesResponseType<UserResponse>(200), ProducesResponseType(403), ProducesResponseType(404)]
    public async Task<ActionResult<UserResponse>> Get(string userId, CancellationToken ct)
    {
        if (userId != Subject && !User.HasScope(ScopePolicies.Admin)) return Forbid();
        return await users.GetAsync(userId, ct) is { } u ? Ok(u) : NotFound();
    }
}
