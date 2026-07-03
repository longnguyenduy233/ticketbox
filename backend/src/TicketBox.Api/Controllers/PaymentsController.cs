using Microsoft.AspNetCore.Mvc;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Payments;

namespace TicketBox.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    // Same session/user id the client sent when reserving; used to verify ownership at payment.
    private const string UserIdHeader = "X-User-Id";

    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    /// <summary>
    /// Pays for a reservation: creates the order and marks the reservation Completed. Succeeds only
    /// if the reservation exists, belongs to the caller, and hasn't expired. Idempotent — a repeat
    /// call for the same reservation returns the original order.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(PaymentResult), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PaymentResult>> Pay(
        [FromBody] CreatePaymentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = ResolveUserId();

        var result = await _paymentService.PayAsync(request, userId, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = result.OrderId }, result);
    }

    /// <summary>Returns a completed order for the booking success page (supports refresh/deep-link).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PaymentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentResult>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetByIdAsync(id, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    // Use the caller-supplied id when present and valid; otherwise mint one (which will fail the
    // ownership check, correctly rejecting a payment with no matching reservation owner).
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
