using Microsoft.AspNetCore.SignalR;

namespace TicketBox.Api.Hubs;

/// <summary>
/// Real-time inventory hub. Clients connect here to receive ticket availability updates; the
/// server pushes events (see <see cref="TicketBox.Core.Realtime.RealtimeEvents"/>). No client-to-
/// server methods are needed — this is a one-way broadcast channel.
/// </summary>
public class InventoryHub : Hub
{
}
