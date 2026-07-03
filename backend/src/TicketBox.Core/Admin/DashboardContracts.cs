namespace TicketBox.Core.Admin;

/// <summary>Live admin dashboard snapshot: aggregate ticket stats, revenue, and active holds.</summary>
public record DashboardStats(
    int TotalTickets,
    int RemainingTickets,
    int ReservedTickets,
    int SoldTickets,
    decimal TotalRevenue,
    IReadOnlyList<TicketTypeStats> TicketTypes,
    IReadOnlyList<ActiveReservationDto> ActiveReservations);

/// <summary>Per-category breakdown of inventory and revenue.</summary>
public record TicketTypeStats(
    Guid TicketTypeId,
    string Name,
    decimal Price,
    int Total,
    int Remaining,
    int Reserved,
    int Sold,
    decimal Revenue);

/// <summary>A currently-held reservation, for the live active-reservations table.</summary>
public record ActiveReservationDto(
    Guid ReservationId,
    Guid UserId,
    string TicketTypeName,
    int Quantity,
    string Status,
    DateTime ExpiresAt);
