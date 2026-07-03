using Microsoft.AspNetCore.Mvc;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Reservations;

namespace TicketBox.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReservationsController : ControllerBase
{
    // Header carrying the caller's session/user id. Absent auth, the client persists this across
    // reserve -> payment so ownership can be verified later.
    private const string UserIdHeader = "X-User-Id";

    private readonly IReservationService _reservationService;

    public ReservationsController(IReservationService reservationService)
    {
        _reservationService = reservationService;
    }

    /// <summary>Reserves tickets and starts the 5-minute hold. Returns the reservation and its expiry.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ReservationResult), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReservationResult>> Reserve(
        [FromBody] ReserveTicketRequest request,
        CancellationToken cancellationToken)
    {
        var userId = ResolveUserId();

        var result = await _reservationService.ReserveAsync(request, userId, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = result.ReservationId }, result);
    }

    /// <summary>Returns a reservation (including its expiry) for the booking page and countdown.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ReservationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReservationResult>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var reservation = await _reservationService.GetByIdAsync(id, cancellationToken);
        return reservation is null ? NotFound() : Ok(reservation);
    }

    // Use the caller-supplied id when present and valid; otherwise mint a fresh session id.
    private Guid ResolveUserId()
    {
        if (Request.Headers.TryGetValue(UserIdHeader, out var value)
            && Guid.TryParse(value.ToString(), out var userId))
        {
            return userId;
        }

        return Guid.NewGuid();
    }
}
