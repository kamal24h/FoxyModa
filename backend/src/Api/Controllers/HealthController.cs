using Microsoft.AspNetCore.Mvc;

namespace FoxyModa.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { service = "FoxyModa", status = "alive" });
}
