namespace TicketBox.Core.Exceptions;

/// <summary>
/// Raised when a payment (or other action) targets a reservation whose 5-minute hold has already
/// lapsed. Maps to HTTP 409 Conflict: the reservation exists but is no longer in a payable state.
/// </summary>
public sealed class ReservationExpiredException : DomainException
{
    public ReservationExpiredException(string message) : base(message) { }
}
