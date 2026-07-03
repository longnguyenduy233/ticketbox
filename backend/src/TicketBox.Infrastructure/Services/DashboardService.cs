using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Admin;
using TicketBox.Core.Enums;
using TicketBox.Core.Interfaces;
using TicketBox.Infrastructure.Persistence;

namespace TicketBox.Infrastructure.Services;

/// <summary>
/// Computes the admin dashboard snapshot. Inventory is decremented at reservation time, so across
/// a ticket type: Total = Remaining + Reserved(active holds) + Sold(completed). Revenue comes from
/// successful orders.
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _context;

    public DashboardService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var ticketTypes = await _context.TicketTypes
            .AsNoTracking()
            .OrderByDescending(t => t.Price)
            .ToListAsync(cancellationToken);

        // Held (Reserved) and sold (Completed) quantities per ticket type.
        var reservedByType = await _context.Reservations
            .AsNoTracking()
            .Where(r => r.Status == ReservationStatus.Reserved)
            .GroupBy(r => r.TicketTypeId)
            .Select(g => new { TicketTypeId = g.Key, Quantity = g.Sum(r => r.Quantity) })
            .ToDictionaryAsync(x => x.TicketTypeId, x => x.Quantity, cancellationToken);

        var soldByType = await _context.Reservations
            .AsNoTracking()
            .Where(r => r.Status == ReservationStatus.Completed)
            .GroupBy(r => r.TicketTypeId)
            .Select(g => new { TicketTypeId = g.Key, Quantity = g.Sum(r => r.Quantity) })
            .ToDictionaryAsync(x => x.TicketTypeId, x => x.Quantity, cancellationToken);

        // Revenue per ticket type from successful payments (join order -> reservation).
        var revenueByType = await _context.Orders
            .AsNoTracking()
            .Where(o => o.PaymentStatus == PaymentStatus.Success && o.Reservation != null)
            .GroupBy(o => o.Reservation!.TicketTypeId)
            .Select(g => new { TicketTypeId = g.Key, Revenue = g.Sum(o => o.TotalAmount) })
            .ToDictionaryAsync(x => x.TicketTypeId, x => x.Revenue, cancellationToken);

        var perType = ticketTypes
            .Select(t => new TicketTypeStats(
                t.Id,
                t.Name,
                t.Price,
                t.TotalQuantity,
                t.RemainingQuantity,
                reservedByType.GetValueOrDefault(t.Id),
                soldByType.GetValueOrDefault(t.Id),
                revenueByType.GetValueOrDefault(t.Id)))
            .ToList();

        var activeReservations = await _context.Reservations
            .AsNoTracking()
            .Where(r => r.Status == ReservationStatus.Reserved)
            .OrderBy(r => r.ExpiresAt)
            .Select(r => new ActiveReservationDto(
                r.Id,
                r.UserId,
                r.TicketType!.Name,
                r.Quantity,
                r.Status.ToString(),
                r.ExpiresAt))
            .ToListAsync(cancellationToken);

        return new DashboardStats(
            TotalTickets: perType.Sum(t => t.Total),
            RemainingTickets: perType.Sum(t => t.Remaining),
            ReservedTickets: perType.Sum(t => t.Reserved),
            SoldTickets: perType.Sum(t => t.Sold),
            TotalRevenue: perType.Sum(t => t.Revenue),
            TicketTypes: perType,
            ActiveReservations: activeReservations);
    }
}
