namespace TicketBox.Core.Reservations;

/// <summary>Request to hold <paramref name="Quantity"/> tickets of a given type.</summary>
public record ReserveTicketRequest(Guid TicketTypeId, int Quantity);

/// <summary>
/// Details of a reservation returned to the client. Includes <c>ExpiresAt</c> so the frontend
/// can drive the synchronized 5-minute countdown.
/// </summary>
public record ReservationResult(
    Guid ReservationId,
    Guid UserId,
    Guid TicketTypeId,
    string TicketTypeName,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    string Status,
    DateTime ReservedAt,
    DateTime ExpiresAt);
