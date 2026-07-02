namespace TicketBox.Core.Enums;

/// <summary>
/// Lifecycle of a ticket reservation. A reservation starts <see cref="Reserved"/>, then either
/// becomes <see cref="Completed"/> on payment or <see cref="Expired"/> when the 5-minute hold lapses.
/// </summary>
public enum ReservationStatus
{
    Reserved = 0,
    Completed = 1,
    Expired = 2,
}
