using TicketBox.Core.Reservations;

namespace TicketBox.Core.Interfaces;

/// <summary>
/// Core reservation workflow: atomically validates inventory, reduces it, and creates a
/// time-boxed hold. Implementations must prevent overselling under concurrent requests.
/// </summary>
public interface IReservationService
{
    /// <summary>
    /// Reserves tickets for <paramref name="userId"/>. Throws a domain exception on invalid input,
    /// missing ticket type, insufficient inventory, or unresolved concurrency conflict.
    /// </summary>
    Task<ReservationResult> ReserveAsync(
        ReserveTicketRequest request,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ReservationResult?> GetByIdAsync(Guid reservationId, CancellationToken cancellationToken = default);
}
