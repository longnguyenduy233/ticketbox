using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Enums;
using TicketBox.Core.Exceptions;
using TicketBox.Core.Reservations;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Persistence.Configurations;
using TicketBox.Infrastructure.Services;
using Xunit;

namespace TicketBox.UnitTests.HighConcurrency;

/// <summary>
/// Phase 16 — simulates 5,000 concurrent reservation attempts against the full 500-ticket pool.
/// Requires SQL Server (RowVersion concurrency only works on a relational provider).
/// </summary>
[Trait("Category", "HighConcurrency")]
public class ConcurrentReservationTests
{
    private const int ConcurrentUsers = 5_000;

    [Fact]
    public async Task FiveThousandConcurrentUsers_NeverOversell_AndInventoryConserved()
    {
        var database = $"TicketBox_HighConc_{Guid.NewGuid():N}";
        var options = SqlServerTestHelper.BuildOptions(SqlServerTestHelper.ConnectionString(database));

        if (!await SqlServerTestHelper.TryEnsureDatabaseAsync(options))
        {
            return;
        }

        try
        {
            // Pool the full 500-ticket event inventory into Standard for this burst test.
            await using (var seed = new ApplicationDbContext(options))
            {
                foreach (var ticketType in await seed.TicketTypes.ToListAsync())
                {
                    if (ticketType.Id == TicketTypeConfiguration.StandardId)
                    {
                        ticketType.TotalQuantity = SqlServerTestHelper.TotalEventTickets;
                        ticketType.RemainingQuantity = SqlServerTestHelper.TotalEventTickets;
                    }
                    else
                    {
                        ticketType.TotalQuantity = 0;
                        ticketType.RemainingQuantity = 0;
                    }
                }

                await seed.SaveChangesAsync();
            }

            var tasks = Enumerable.Range(0, ConcurrentUsers).Select(async _ =>
            {
                await using var context = new ApplicationDbContext(options);
                var service = new ReservationService(
                    context,
                    new ReservationOptions { HoldMinutes = 5, MaxQuantityPerReservation = 10 },
                    TimeProvider.System);

                try
                {
                    await service.ReserveAsync(
                        new ReserveTicketRequest(TicketTypeConfiguration.StandardId, 1),
                        Guid.NewGuid());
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
            var remaining = await verify.TicketTypes.SumAsync(t => t.RemainingQuantity);
            var reservedQty = await verify.Reservations
                .Where(r => r.Status == ReservationStatus.Reserved)
                .SumAsync(r => r.Quantity);

            // Core guarantees from Phase 16 acceptance criteria.
            Assert.True(successCount <= SqlServerTestHelper.TotalEventTickets,
                $"Oversold: {successCount} reservations succeeded for {SqlServerTestHelper.TotalEventTickets} tickets.");
            Assert.Equal(successCount, reservedQty);
            Assert.Equal(SqlServerTestHelper.TotalEventTickets - successCount, remaining);
            Assert.True(remaining >= 0);
            Assert.True(successCount < ConcurrentUsers, "Expected some requests to be rejected.");
            await SqlServerTestHelper.AssertInventoryConservationAsync(verify);
        }
        finally
        {
            await using var cleanup = new ApplicationDbContext(options);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }
}
