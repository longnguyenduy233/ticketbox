using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Core.Enums;
using TicketBox.Core.Exceptions;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Payments;
using TicketBox.Infrastructure.Persistence;

namespace TicketBox.Infrastructure.Services;

/// <summary>
/// Payment simulation. A successful payment creates an <see cref="Order"/> and permanently marks
/// the reservation <c>Completed</c> (its tickets stay sold and are never returned to inventory).
/// Idempotency is guaranteed two ways: a pre-check returns the existing order for a reservation,
/// and the one-to-one unique FK on <c>Order.ReservationId</c> blocks a duplicate at the database
/// level under concurrent requests.
/// </summary>
public class PaymentService : IPaymentService
{
    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;
    private readonly IInventoryNotifier? _notifier;

    public PaymentService(
        ApplicationDbContext context,
        TimeProvider timeProvider,
        IInventoryNotifier? notifier = null)
    {
        _context = context;
        _timeProvider = timeProvider;
        _notifier = notifier;
    }

    public async Task<PaymentResult> PayAsync(
        CreatePaymentRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        // Idempotency (fast path): already paid -> return the existing order, don't create another.
        var existing = await FindByReservationAsync(request.ReservationId, cancellationToken);
        if (existing is not null)
        {
            EnsureOwnership(existing.Value.OwnerId, userId);
            return existing.Value.Result;
        }

        var reservation = await _context.Reservations
            .Include(r => r.TicketType)
            .FirstOrDefaultAsync(r => r.Id == request.ReservationId, cancellationToken)
            ?? throw NotFoundException.For("Reservation", request.ReservationId);

        EnsureOwnership(reservation.UserId, userId);

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        // Purchase rule: only a live hold can be paid (not already released, not past its expiry).
        if (reservation.Status == ReservationStatus.Expired || reservation.ExpiresAt <= now)
        {
            throw new ReservationExpiredException(
                "This reservation has expired. Please start a new booking.");
        }

        var ticketType = reservation.TicketType
            ?? throw NotFoundException.For("Ticket type", reservation.TicketTypeId);

        var order = new Order
        {
            ReservationId = reservation.Id,
            TotalAmount = ticketType.Price * reservation.Quantity,
            PaymentStatus = PaymentStatus.Success,
            PurchasedAt = now,
        };
        _context.Orders.Add(order);
        reservation.Status = ReservationStatus.Completed;

        try
        {
            // Order insert + reservation completion commit atomically.
            await _context.SaveChangesAsync(cancellationToken);

            // Tell clients these tickets are now permanently sold.
            if (_notifier is not null)
            {
                await _notifier.TicketSoldAsync(ticketType.Id, reservation.Quantity, cancellationToken);
            }

            return Map(order, reservation, ticketType);
        }
        catch (DbUpdateException)
        {
            // Either a concurrent payment won (unique FK on ReservationId) or the cleanup worker
            // expired this reservation first. Reload to resolve the idempotent outcome.
            _context.ChangeTracker.Clear();

            var raced = await FindByReservationAsync(request.ReservationId, cancellationToken);
            if (raced is not null)
            {
                return raced.Value.Result;
            }

            throw new ConcurrencyConflictException(
                "Payment could not be completed due to a conflict. Please try again.");
        }
    }

    public async Task<PaymentResult?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.Reservation!)
                .ThenInclude(r => r.TicketType!)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        return ToResult(order);
    }

    private async Task<(PaymentResult Result, Guid OwnerId)?> FindByReservationAsync(
        Guid reservationId,
        CancellationToken cancellationToken)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.Reservation!)
                .ThenInclude(r => r.TicketType!)
            .FirstOrDefaultAsync(o => o.ReservationId == reservationId, cancellationToken);

        if (order?.Reservation?.TicketType is null)
        {
            return null;
        }

        return (Map(order, order.Reservation, order.Reservation.TicketType), order.Reservation.UserId);
    }

    private static PaymentResult? ToResult(Order? order) =>
        order?.Reservation?.TicketType is null
            ? null
            : Map(order, order.Reservation, order.Reservation.TicketType);

    // Absent real auth, the reservation's creator must match the paying caller (spec purchase rule).
    private static void EnsureOwnership(Guid ownerId, Guid callerId)
    {
        if (ownerId != callerId)
        {
            throw new ValidationException("This reservation belongs to another user.");
        }
    }

    private static PaymentResult Map(Order order, Reservation reservation, TicketType ticketType) =>
        new(
            order.Id,
            reservation.Id,
            reservation.TicketTypeId,
            ticketType.Name,
            reservation.Quantity,
            order.TotalAmount,
            order.PaymentStatus.ToString(),
            order.PurchasedAt);
}
