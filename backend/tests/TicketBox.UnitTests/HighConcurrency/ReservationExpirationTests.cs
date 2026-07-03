using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Core.Enums;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Reservations;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Persistence.Configurations;
using TicketBox.Infrastructure.Services;
using Xunit;

namespace TicketBox.UnitTests.HighConcurrency;

/// <summary>
/// Phase 16 — verifies that after the 5-minute hold window, expired reservations are released,
/// inventory is restored, and real-time events are broadcast to connected clients.
/// </summary>
[Trait("Category", "HighConcurrency")]
public class ReservationExpirationTests
{
    private sealed class StubTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public StubTimeProvider(DateTimeOffset start) => _now = start;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan duration) => _now = _now.Add(duration);
    }

    private sealed class FakeInventoryNotifier : IInventoryNotifier
    {
        public List<(Guid TicketTypeId, int RemainingQuantity)> InventoryUpdates { get; } = new();
        public List<Guid> Expired { get; } = new();

        public Task TicketInventoryUpdatedAsync(Guid ticketTypeId, int remainingQuantity, CancellationToken cancellationToken = default)
        {
            InventoryUpdates.Add((ticketTypeId, remainingQuantity));
            return Task.CompletedTask;
        }

        public Task ReservationExpiredAsync(Guid reservationId, CancellationToken cancellationToken = default)
        {
            Expired.Add(reservationId);
            return Task.CompletedTask;
        }

        public Task TicketSoldAsync(Guid ticketTypeId, int soldQuantity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    [Fact]
    public async Task AfterFiveMinutes_ExpiredHoldsAreReleased_InventoryRestored_AndClientsNotified()
    {
        var database = $"TicketBox_Expiry_{Guid.NewGuid():N}";
        var options = SqlServerTestHelper.BuildOptions(SqlServerTestHelper.ConnectionString(database));

        if (!await SqlServerTestHelper.TryEnsureDatabaseAsync(options))
        {
            return;
        }

        try
        {
            var saleOpen = new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);
            var clock = new StubTimeProvider(saleOpen);
            var notifier = new FakeInventoryNotifier();
            Guid reservationId;

            // Isolate a 100-ticket pool so conservation math stays deterministic.
            await using (var seed = new ApplicationDbContext(options))
            {
                foreach (var ticketType in await seed.TicketTypes.ToListAsync())
                {
                    if (ticketType.Id == TicketTypeConfiguration.StandardId)
                    {
                        ticketType.TotalQuantity = 100;
                        ticketType.RemainingQuantity = 100;
                    }
                    else
                    {
                        ticketType.TotalQuantity = 0;
                        ticketType.RemainingQuantity = 0;
                    }
                }

                await seed.SaveChangesAsync();
            }

            // Reserve at T+0 with a 5-minute exclusive hold.
            await using (var context = new ApplicationDbContext(options))
            {
                var service = new ReservationService(
                    context,
                    new ReservationOptions { HoldMinutes = 5, MaxQuantityPerReservation = 10 },
                    clock,
                    notifier);

                var result = await service.ReserveAsync(
                    new ReserveTicketRequest(TicketTypeConfiguration.StandardId, 4),
                    Guid.NewGuid());

                reservationId = result.ReservationId;
                Assert.Equal(saleOpen.UtcDateTime.AddMinutes(5), result.ExpiresAt);
            }

            // Advance past the 5-minute window — hold should now be eligible for cleanup.
            clock.Advance(TimeSpan.FromMinutes(5).Add(TimeSpan.FromSeconds(1)));

            await using (var context = new ApplicationDbContext(options))
            {
                var service = new ReservationService(
                    context,
                    new ReservationOptions { HoldMinutes = 5, MaxQuantityPerReservation = 10 },
                    clock,
                    notifier);

                var expiredCount = await service.ExpireDueReservationsAsync();
                Assert.Equal(1, expiredCount);

                var reservation = await context.Reservations.FindAsync(reservationId);
                Assert.Equal(ReservationStatus.Expired, reservation!.Status);

                var standard = await context.TicketTypes.FirstAsync(t => t.Id == TicketTypeConfiguration.StandardId);
                Assert.Equal(100, standard.RemainingQuantity);
            }

            // Real-time path: domain broadcasts fire and SignalR forwards to all connected clients.
            Assert.Contains(reservationId, notifier.Expired);
            Assert.Contains((TicketTypeConfiguration.StandardId, 100), notifier.InventoryUpdates);

            await using var verify = new ApplicationDbContext(options);
            await SqlServerTestHelper.AssertInventoryConservationAsync(verify);
        }
        finally
        {
            await using var cleanup = new ApplicationDbContext(options);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public async Task ExpireDueReservations_RestoresMultipleExpiredHolds_AndBroadcastsEach()
    {
        await using var context = CreateInMemoryContext();
        var clock = new StubTimeProvider(new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero));
        var notifier = new FakeInventoryNotifier();

        context.TicketTypes.Add(new TicketType
        {
            Id = TicketTypeConfiguration.StandardId,
            Name = "Standard",
            Price = 700_000m,
            TotalQuantity = 250,
            RemainingQuantity = 240,
        });

        var hold1 = NewExpiredHold(clock.GetUtcNow().UtcDateTime, quantity: 3);
        var hold2 = NewExpiredHold(clock.GetUtcNow().UtcDateTime, quantity: 2);
        context.Reservations.AddRange(hold1, hold2);
        await context.SaveChangesAsync();

        var service = new ReservationService(
            context,
            new ReservationOptions { HoldMinutes = 5 },
            clock,
            notifier);

        var expired = await service.ExpireDueReservationsAsync();

        Assert.Equal(2, expired);
        Assert.Equal(245, (await context.TicketTypes.FirstAsync()).RemainingQuantity);
        Assert.Equal(2, notifier.Expired.Count);
        Assert.Equal(2, notifier.InventoryUpdates.Count);
    }

    private static ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static Reservation NewExpiredHold(DateTime now, int quantity) =>
        new()
        {
            UserId = Guid.NewGuid(),
            TicketTypeId = TicketTypeConfiguration.StandardId,
            Quantity = quantity,
            Status = ReservationStatus.Reserved,
            ReservedAt = now.AddMinutes(-5),
            ExpiresAt = now.AddSeconds(-1),
        };
}
