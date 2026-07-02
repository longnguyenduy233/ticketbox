using TicketBox.Core.Common;

namespace TicketBox.Core.Entities;

/// <summary>
/// A category of ticket (e.g. VIP, Premium, Standard) with its own price and inventory.
/// <see cref="RemainingQuantity"/> is the live availability decremented on reservation and
/// restored on expiration; it is guarded by the inherited <c>RowVersion</c> concurrency token
/// to prevent overselling under concurrent requests.
/// </summary>
public class TicketType : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int TotalQuantity { get; set; }

    public int RemainingQuantity { get; set; }

    // Reservations placed against this ticket type.
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
