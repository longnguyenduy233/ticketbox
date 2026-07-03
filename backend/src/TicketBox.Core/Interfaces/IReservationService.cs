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

    /// <summary>
    /// Releases every reservation whose hold window has elapsed: restores its quantity to the
    /// ticket type's inventory and marks it <c>Expired</c>. Implementations must be idempotent —
    /// a reservation is released at most once even under concurrent sweeps or a racing payment.
    /// Returns the number of reservations expired.
    /// </summary>
    Task<int> ExpireDueReservationsAsync(CancellationToken cancellationToken = default);
}
