using TicketBox.Core.Admin;

namespace TicketBox.Core.Interfaces;

/// <summary>Aggregates live sales statistics for the admin dashboard.</summary>
public interface IDashboardService
{
    Task<DashboardStats> GetStatsAsync(CancellationToken cancellationToken = default);
}
