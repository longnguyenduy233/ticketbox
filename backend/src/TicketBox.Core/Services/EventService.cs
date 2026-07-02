using TicketBox.Core.Enums;
using TicketBox.Core.Events;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Specifications;

namespace TicketBox.Core.Services;

/// <summary>
/// Combines static concert metadata with live ticket inventory to produce the landing-page view.
/// <see cref="TimeProvider"/> is injected so booking-status logic is deterministic under test.
/// </summary>
public class EventService : IEventService
{
    private readonly IGenericRepository<Entities.TicketType> _ticketTypeRepository;
    private readonly EventInfo _eventInfo;
    private readonly TimeProvider _timeProvider;

    public EventService(
        IGenericRepository<Entities.TicketType> ticketTypeRepository,
        EventInfo eventInfo,
        TimeProvider timeProvider)
    {
        _ticketTypeRepository = ticketTypeRepository;
        _eventInfo = eventInfo;
        _timeProvider = timeProvider;
    }

    public async Task<EventSummary> GetEventAsync(CancellationToken cancellationToken = default)
    {
        var ticketTypes = await _ticketTypeRepository.ListAsync(
            new TicketTypesOrderedByPriceSpec(),
            cancellationToken);

        var totalTickets = ticketTypes.Sum(t => t.TotalQuantity);
        var remainingTickets = ticketTypes.Sum(t => t.RemainingQuantity);

        var bookingStatus = ResolveBookingStatus(remainingTickets);

        var ticketTypeSummaries = ticketTypes
            .Select(t => new TicketTypeSummary(
                t.Id,
                t.Name,
                t.Price,
                t.TotalQuantity,
                t.RemainingQuantity))
            .ToList();

        return new EventSummary(
            _eventInfo.Title,
            _eventInfo.Description,
            _eventInfo.Venue,
            _eventInfo.SaleStartTimeUtc,
            bookingStatus,
            totalTickets,
            remainingTickets,
            ticketTypeSummaries);
    }

    // Sale not open until the start time; once open, availability determines OnSale vs SoldOut.
    private BookingStatus ResolveBookingStatus(int remainingTickets)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        if (nowUtc < _eventInfo.SaleStartTimeUtc)
        {
            return BookingStatus.NotYetOpen;
        }

        return remainingTickets > 0 ? BookingStatus.OnSale : BookingStatus.SoldOut;
    }
}
