using FoxyModa.Identity.Infrastructure;
using System.Data.Common;
using Microsoft.AspNetCore.Mvc;

namespace FoxyModa.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController : ControllerBase
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("ready")]
    public async Task<IActionResult> Ready([FromServices] IdentityDbContext db,
        [FromServices] ILogger<HealthController> log, CancellationToken aborted)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(aborted);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            if (await IdentityDatabase.IsReadyAsync(db, deadline.Token))
                return Ok(new { service = "FoxyModa", status = "ready" });
        }
        catch (Exception e) when (e is DbException or TimeoutException ||
            (e is OperationCanceledException && !aborted.IsCancellationRequested))
        {
            log.LogWarning("Identity readiness check failed: {Kind}", e.GetType().Name);
        }
        return StatusCode(StatusCodes.Status503ServiceUnavailable,
            new { service = "FoxyModa", status = "not_ready" });
    }

    [HttpGet]
    public IActionResult Get() => Ok(new { service = "FoxyModa", status = "alive" });
}
