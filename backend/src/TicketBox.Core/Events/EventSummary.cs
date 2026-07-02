using TicketBox.Core.Enums;

namespace TicketBox.Core.Events;

/// <summary>
/// Read model returned by <c>GET /api/events</c>: concert info plus live ticket availability.
/// </summary>
public record EventSummary(
    string Title,
    string Description,
    string Venue,
    DateTime SaleStartTimeUtc,
    BookingStatus BookingStatus,
    int TotalTickets,
    int RemainingTickets,
    IReadOnlyList<TicketTypeSummary> TicketTypes);

/// <summary>
/// A single ticket category with its current remaining inventory.
/// </summary>
public record TicketTypeSummary(
    Guid Id,
    string Name,
    decimal Price,
    int TotalQuantity,
    int RemainingQuantity);
