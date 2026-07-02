using TicketBox.Core.Common;
using TicketBox.Core.Enums;

namespace TicketBox.Core.Entities;

/// <summary>
/// A completed purchase created when a reservation is successfully paid. One order per reservation,
/// which enforces idempotent payment (a second payment for the same reservation cannot create a duplicate).
/// </summary>
public class Order : BaseEntity
{
    public Guid ReservationId { get; set; }

    public decimal TotalAmount { get; set; }

    public PaymentStatus PaymentStatus { get; set; }

    public DateTime PurchasedAt { get; set; }

    public Reservation? Reservation { get; set; }
}
