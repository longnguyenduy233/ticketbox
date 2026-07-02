using Microsoft.AspNetCore.Mvc;
using TicketBox.Core.Events;
using TicketBox.Core.Interfaces;

namespace TicketBox.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    /// <summary>
    /// Returns concert information, ticket types, and live remaining inventory for the landing page.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(EventSummary), StatusCodes.Status200OK)]
    public async Task<ActionResult<EventSummary>> GetEvent(CancellationToken cancellationToken)
    {
        var summary = await _eventService.GetEventAsync(cancellationToken);
        return Ok(summary);
    }
}
