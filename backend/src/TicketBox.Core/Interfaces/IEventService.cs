using TicketBox.Core.Events;

namespace TicketBox.Core.Interfaces;

/// <summary>
/// Builds the landing-page event view (concert info + live ticket availability + booking status).
/// </summary>
public interface IEventService
{
    Task<EventSummary> GetEventAsync(CancellationToken cancellationToken = default);
}
