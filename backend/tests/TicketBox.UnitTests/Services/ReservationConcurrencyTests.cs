using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Core.Exceptions;
using TicketBox.Core.Reservations;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Services;
using Xunit;

namespace TicketBox.UnitTests.Services;

/// <summary>
/// Integration test proving overselling protection against a real SQL Server (the concurrency
/// token only works on a relational provider). Uses a throwaway database and skips gracefully
/// when SQL Server isn't reachable (e.g. CI without the Docker container).
/// </summary>
[Trait("Category", "Integration")]
public class ReservationConcurrencyTests
{
    private static readonly Guid VipId = new("11111111-1111-1111-1111-111111111111");

    private static string ConnectionString(string database) =>
        $"Server=localhost,1433;Database={database};User Id=sa;Password=Your_password123;TrustServerCertificate=True";

    private static DbContextOptions<ApplicationDbContext> BuildOptions(string connectionString) =>
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

    [Fact]
    public async Task ConcurrentReservations_NeverOversell_AndInventoryNeverGoesNegative()
    {
        const int initialInventory = 10;
        const int concurrentRequests = 40;

        var database = $"TicketBox_ConcTest_{Guid.NewGuid():N}";
        var connectionString = ConnectionString(database);
        var options = BuildOptions(connectionString);

        // Skip when SQL Server is not available in this environment.
        await using (var probe = new ApplicationDbContext(options))
        {
            try
            {
                await probe.Database.EnsureCreatedAsync();
            }
            catch (SqlException)
            {
                return;
            }

            // Constrain VIP inventory so the burst of requests exceeds what's available.
            var vip = await probe.TicketTypes.FirstAsync(t => t.Id == VipId);
            vip.RemainingQuantity = initialInventory;
            await probe.SaveChangesAsync();
        }

        try
        {
            // Each request gets its own context (DbContext is not thread-safe) and reserves 1 ticket.
            var tasks = Enumerable.Range(0, concurrentRequests).Select(async _ =>
            {
                await using var context = new ApplicationDbContext(options);
                var service = new ReservationService(
                    context,
                    new ReservationOptions { HoldMinutes = 5, MaxQuantityPerReservation = 10 },
                    TimeProvider.System);
                try
                {
                    await service.ReserveAsync(new ReserveTicketRequest(VipId, 1), Guid.NewGuid());
                    return true;
                }
                catch (InsufficientInventoryException)
                {
                    return false;
                }
                catch (ConcurrencyConflictException)
                {
                    return false;
                }
            });

            var results = await Task.WhenAll(tasks);
            var successCount = results.Count(ok => ok);

            await using var verify = new ApplicationDbContext(options);
            var remaining = (await verify.TicketTypes.FirstAsync(t => t.Id == VipId)).RemainingQuantity;
            var reservationCount = await verify.Reservations.CountAsync();
            var reservedQuantity = await verify.Reservations.SumAsync(r => r.Quantity);

            // Core guarantees: no overselling and inventory never negative.
            Assert.True(successCount <= initialInventory, $"Oversold: {successCount} > {initialInventory}");
            Assert.True(remaining >= 0, "Remaining inventory went negative.");
            // Consistency: every successful reservation decremented inventory by exactly its quantity.
            Assert.Equal(initialInventory - successCount, remaining);
            Assert.Equal(successCount, reservationCount);
            Assert.Equal(successCount, reservedQuantity);
            // With more requests than inventory, some must have been rejected.
            Assert.True(successCount < concurrentRequests);
        }
        finally
        {
            await using var cleanup = new ApplicationDbContext(options);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }
}
