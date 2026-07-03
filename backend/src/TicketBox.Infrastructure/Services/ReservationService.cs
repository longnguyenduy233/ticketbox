using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Core.Enums;
using TicketBox.Core.Exceptions;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Reservations;
using TicketBox.Infrastructure.Persistence;

namespace TicketBox.Infrastructure.Services;

/// <summary>
/// Reservation workflow with overselling protection. Inventory is guarded by the TicketType
/// <c>RowVersion</c> optimistic-concurrency token: two racing requests read the same remaining
/// count, but only one SaveChanges succeeds; the loser gets a <see cref="DbUpdateConcurrencyException"/>,
/// reloads the fresh count, re-validates, and retries. This guarantees remaining never goes negative.
/// </summary>
public class ReservationService : IReservationService
{
    // Bounded retries so a hot ticket type can't loop forever; exceeding this surfaces a 409.
    private const int MaxConcurrencyRetries = 5;

    private readonly ApplicationDbContext _context;
    private readonly ReservationOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly IInventoryNotifier? _notifier;

    public ReservationService(
        ApplicationDbContext context,
        ReservationOptions options,
        TimeProvider timeProvider,
        IInventoryNotifier? notifier = null)
    {
        _context = context;
        _options = options;
        _timeProvider = timeProvider;
        _notifier = notifier;
    }

    public async Task<ReservationResult> ReserveAsync(
        ReserveTicketRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateQuantity(request.Quantity);

        for (var attempt = 1; ; attempt++)
        {
            var ticketType = await _context.TicketTypes
                .FirstOrDefaultAsync(t => t.Id == request.TicketTypeId, cancellationToken)
                ?? throw NotFoundException.For("Ticket type", request.TicketTypeId);

            // Business rule: never reserve more than what remains (prevents overselling).
            if (ticketType.RemainingQuantity <= 0)
            {
                throw InsufficientInventoryException.SoldOut();
            }

            if (ticketType.RemainingQuantity < request.Quantity)
            {
                throw InsufficientInventoryException.NotEnough(request.Quantity, ticketType.RemainingQuantity);
            }

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            ticketType.RemainingQuantity -= request.Quantity;

            var reservation = new Reservation
            {
                UserId = userId,
                TicketTypeId = ticketType.Id,
                Quantity = request.Quantity,
                Status = ReservationStatus.Reserved,
                ReservedAt = now,
                ExpiresAt = now.Add(_options.HoldDuration),
            };
            _context.Reservations.Add(reservation);

            try
            {
                // Single transaction: the inventory decrement and the reservation insert commit together.
                await _context.SaveChangesAsync(cancellationToken);

                // Tell every client inventory dropped so their availability updates live.
                if (_notifier is not null)
                {
                    await _notifier.TicketInventoryUpdatedAsync(
                        ticketType.Id, ticketType.RemainingQuantity, cancellationToken);
                }

                return Map(reservation, ticketType);
            }
            catch (DbUpdateConcurrencyException)
            {
                // Someone else changed this ticket type first. Drop tracked state and retry with fresh data.
                if (attempt >= MaxConcurrencyRetries)
                {
                    throw new ConcurrencyConflictException(
                        "The ticket inventory is changing too quickly. Please try again.");
                }

                _context.ChangeTracker.Clear();
            }
        }
    }

    public async Task<ReservationResult?> GetByIdAsync(
        Guid reservationId,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _context.Reservations
            .AsNoTracking()
            .Include(r => r.TicketType)
            .FirstOrDefaultAsync(r => r.Id == reservationId, cancellationToken);

        return reservation is null ? null : Map(reservation, reservation.TicketType!);
    }

    public async Task<int> ExpireDueReservationsAsync(CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        // Read ids first so each reservation is released in its own SaveChanges. This isolates
        // an optimistic-concurrency conflict to a single item instead of failing the whole batch.
        var dueIds = await _context.Reservations
            .AsNoTracking()
            .Where(r => r.Status == ReservationStatus.Reserved && r.ExpiresAt <= now)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        var expiredCount = 0;

        foreach (var reservationId in dueIds)
        {
            var reservation = await _context.Reservations
                .Include(r => r.TicketType)
                .FirstOrDefaultAsync(r => r.Id == reservationId, cancellationToken);

            // Re-check status on the fresh load: a payment may have completed it, or a prior
            // sweep already expired it. This is the primary guard against a duplicate release.
            if (reservation is null || reservation.Status != ReservationStatus.Reserved)
            {
                continue;
            }

            // Return the held tickets to inventory and mark expired — both in one transaction.
            reservation.Status = ReservationStatus.Expired;
            if (reservation.TicketType is not null)
            {
                reservation.TicketType.RemainingQuantity += reservation.Quantity;
            }

            // Capture before saving; the change tracker is cleared in finally.
            var releasedTicketTypeId = reservation.TicketTypeId;
            var remainingAfterRelease = reservation.TicketType?.RemainingQuantity;

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                expiredCount++;

                // Notify clients: the hold is gone and inventory went back up.
                if (_notifier is not null)
                {
                    await _notifier.ReservationExpiredAsync(reservationId, cancellationToken);
                    if (remainingAfterRelease is not null)
                    {
                        await _notifier.TicketInventoryUpdatedAsync(
                            releasedTicketTypeId, remainingAfterRelease.Value, cancellationToken);
                    }
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                // Another worker or a racing payment updated the row first; skip to avoid a
                // double release. The RowVersion token makes this the secondary safety net.
            }
            finally
            {
                // Detach tracked entities so the next iteration (and any failed save) starts clean.
                _context.ChangeTracker.Clear();
            }
        }

        return expiredCount;
    }

    private void ValidateQuantity(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ValidationException("Quantity must be greater than zero.");
        }

        if (quantity > _options.MaxQuantityPerReservation)
        {
            throw new ValidationException(
                $"Quantity must not exceed {_options.MaxQuantityPerReservation} per reservation.");
        }
    }

    private static ReservationResult Map(Reservation reservation, TicketType ticketType) =>
        new(
            reservation.Id,
            reservation.UserId,
            reservation.TicketTypeId,
            ticketType.Name,
            reservation.Quantity,
            ticketType.Price,
            ticketType.Price * reservation.Quantity,
            reservation.Status.ToString(),
            reservation.ReservedAt,
            reservation.ExpiresAt);
}
