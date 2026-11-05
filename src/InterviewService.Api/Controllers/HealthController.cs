using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InterviewService.Api.Controllers;

[ApiController]
[Route("api/health")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    /// <summary>Public liveness check. No token required.</summary>
    [HttpGet] public IActionResult Get() => Ok(new { status = "ok" });
}
