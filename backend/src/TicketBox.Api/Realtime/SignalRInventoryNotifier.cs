using Microsoft.AspNetCore.SignalR;
using TicketBox.Api.Hubs;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Realtime;

namespace TicketBox.Api.Realtime;

/// <summary>
/// SignalR-backed <see cref="IInventoryNotifier"/>. Pushes inventory events to all connected
/// clients. Every send is best-effort: broadcast failures are logged and swallowed so a realtime
/// hiccup never fails a reservation, release, or payment.
/// </summary>
public class SignalRInventoryNotifier : IInventoryNotifier
{
    private readonly IHubContext<InventoryHub> _hub;
    private readonly ILogger<SignalRInventoryNotifier> _logger;

    public SignalRInventoryNotifier(
        IHubContext<InventoryHub> hub,
        ILogger<SignalRInventoryNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public Task TicketInventoryUpdatedAsync(
        Guid ticketTypeId,
        int remainingQuantity,
        CancellationToken cancellationToken = default) =>
        BroadcastAsync(
            RealtimeEvents.TicketInventoryUpdated,
            new TicketInventoryUpdatedEvent(ticketTypeId, remainingQuantity),
            cancellationToken);

    public Task ReservationExpiredAsync(Guid reservationId, CancellationToken cancellationToken = default) =>
        BroadcastAsync(
            RealtimeEvents.ReservationExpired,
            new ReservationExpiredEvent(reservationId),
            cancellationToken);

    public Task TicketSoldAsync(
        Guid ticketTypeId,
        int soldQuantity,
        CancellationToken cancellationToken = default) =>
        BroadcastAsync(
            RealtimeEvents.TicketSold,
            new TicketSoldEvent(ticketTypeId, soldQuantity),
            cancellationToken);

    private async Task BroadcastAsync(string eventName, object payload, CancellationToken cancellationToken)
    {
        try
        {
            await _hub.Clients.All.SendAsync(eventName, payload, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to broadcast {Event} to clients.", eventName);
        }
    }
}
