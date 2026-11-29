using Microsoft.AspNetCore.Mvc;
using Project.Api.DTOs.Responses;
using Project.Api.Services;

namespace Project.Api.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    private readonly IReadinessService _readinessService;

    public HealthController(IReadinessService readinessService)
    {
        _readinessService = readinessService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
    public IActionResult Get() => Ok(new HealthResponse { Status = "ok" });

    // FR-013: for the internal network only; the deployment restricts the access
    [HttpGet("ready")]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetReady()
    {
        var ready = await _readinessService.IsReadyAsync(HttpContext.RequestAborted);
        return ready
            ? Ok(new HealthResponse { Status = "ready" })
            : StatusCode(StatusCodes.Status503ServiceUnavailable, new HealthResponse { Status = "unavailable" });
    }
}
