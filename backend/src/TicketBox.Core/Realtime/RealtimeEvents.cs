namespace TicketBox.Core.Realtime;

/// <summary>Names of the real-time events broadcast to connected clients (spec §10).</summary>
public static class RealtimeEvents
{
    public const string TicketInventoryUpdated = "TicketInventoryUpdated";
    public const string ReservationExpired = "ReservationExpired";
    public const string TicketSold = "TicketSold";
}

/// <summary>Remaining inventory for a ticket type changed (after a reservation or release).</summary>
public record TicketInventoryUpdatedEvent(Guid TicketTypeId, int RemainingQuantity);

/// <summary>A reservation's hold lapsed and was released back to inventory.</summary>
public record ReservationExpiredEvent(Guid ReservationId);

/// <summary>Tickets were permanently sold (payment completed).</summary>
public record TicketSoldEvent(Guid TicketTypeId, int SoldQuantity);
