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

    public ReservationService(
        ApplicationDbContext context,
        ReservationOptions options,
        TimeProvider timeProvider)
    {
        _context = context;
        _options = options;
        _timeProvider = timeProvider;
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
