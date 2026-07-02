using Microsoft.AspNetCore.Mvc;

namespace TicketBox.Api.Controllers;

/// <summary>
/// Lightweight liveness endpoint. Also gives Swagger a documented operation before feature APIs land.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "Healthy",
            timestamp = DateTimeOffset.UtcNow
        });
    }
}
