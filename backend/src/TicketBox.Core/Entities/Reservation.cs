using TicketBox.Core.Common;
using TicketBox.Core.Enums;

namespace TicketBox.Core.Entities;

/// <summary>
/// A temporary hold on a quantity of a ticket type for a user. Exclusive for 5 minutes
/// (<see cref="ReservedAt"/> to <see cref="ExpiresAt"/>) after which the cleanup worker releases it.
/// </summary>
public class Reservation : BaseEntity
{
    // Owning user/session. Auth is out of scope for now, so this is a session-scoped identifier.
    public Guid UserId { get; set; }

    public Guid TicketTypeId { get; set; }

    public int Quantity { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Reserved;

    public DateTime ReservedAt { get; set; }

    // Hold deadline; reservations past this instant are eligible for automatic release.
    public DateTime ExpiresAt { get; set; }

    public TicketType? TicketType { get; set; }

    // Set once the reservation is paid for and converted into an order.
    public Order? Order { get; set; }
}
