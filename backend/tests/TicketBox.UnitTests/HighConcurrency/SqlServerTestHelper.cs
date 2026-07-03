using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Enums;
using TicketBox.Infrastructure.Persistence;

namespace TicketBox.UnitTests.HighConcurrency;

/// <summary>Shared helpers for SQL Server-backed high-concurrency tests (Phase 16).</summary>
internal static class SqlServerTestHelper
{
    internal const int TotalEventTickets = 500;

    internal static string ConnectionString(string database) =>
        $"Server=localhost,1433;Database={database};User Id=sa;Password=Your_password123;TrustServerCertificate=True";

    internal static DbContextOptions<ApplicationDbContext> BuildOptions(string connectionString) =>
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

    /// <summary>Returns false when Docker SQL Server is not running so tests skip gracefully.</summary>
    internal static async Task<bool> TryEnsureDatabaseAsync(DbContextOptions<ApplicationDbContext> options)
    {
        await using var context = new ApplicationDbContext(options);
        try
        {
            await context.Database.EnsureCreatedAsync();
            return true;
        }
        catch (SqlException)
        {
            return false;
        }
    }

    /// <summary>
    /// Conservation law from the spec: available + held + sold quantities always sum to total capacity.
    /// </summary>
    internal static async Task AssertInventoryConservationAsync(ApplicationDbContext context)
    {
        var totalCapacity = await context.TicketTypes.SumAsync(t => t.TotalQuantity);
        var remaining = await context.TicketTypes.SumAsync(t => t.RemainingQuantity);
        var reserved = await context.Reservations
            .Where(r => r.Status == ReservationStatus.Reserved)
            .SumAsync(r => (int?)r.Quantity) ?? 0;
        var sold = await context.Reservations
            .Where(r => r.Status == ReservationStatus.Completed)
            .SumAsync(r => (int?)r.Quantity) ?? 0;

        Assert.Equal(totalCapacity, remaining + reserved + sold);
        Assert.True(remaining >= 0, "Remaining inventory went negative.");
    }
}
