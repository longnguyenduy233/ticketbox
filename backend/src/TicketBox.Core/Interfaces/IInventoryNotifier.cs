namespace TicketBox.Core.Interfaces;

/// <summary>
/// Broadcasts real-time inventory changes to connected clients. Abstracted in Core so domain
/// services stay transport-agnostic; the SignalR implementation lives in the API layer.
/// Implementations must be best-effort — a broadcast failure must never break the business flow.
/// </summary>
public interface IInventoryNotifier
{
    Task TicketInventoryUpdatedAsync(
        Guid ticketTypeId,
        int remainingQuantity,
        CancellationToken cancellationToken = default);

    Task ReservationExpiredAsync(Guid reservationId, CancellationToken cancellationToken = default);

    Task TicketSoldAsync(
        Guid ticketTypeId,
        int soldQuantity,
        CancellationToken cancellationToken = default);
}
