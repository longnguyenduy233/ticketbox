using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Core.Enums;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Payments;
using TicketBox.Core.Reservations;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Services;
using Xunit;

namespace TicketBox.UnitTests.Services;

/// <summary>
/// Verifies the domain services broadcast the right real-time events on reserve, expiry, and
/// payment (spec §10 / Phase 11 "Broadcast Inventory Updates").
/// </summary>
public class InventoryBroadcastTests
{
    private sealed class StubTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeInventoryNotifier : IInventoryNotifier
    {
        public List<(Guid TicketTypeId, int RemainingQuantity)> InventoryUpdates { get; } = new();
        public List<Guid> Expired { get; } = new();
        public List<(Guid TicketTypeId, int SoldQuantity)> Sold { get; } = new();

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

        public Task TicketSoldAsync(Guid ticketTypeId, int soldQuantity, CancellationToken cancellationToken = default)
        {
            Sold.Add((ticketTypeId, soldQuantity));
            return Task.CompletedTask;
        }
    }

    private static readonly DateTimeOffset Now = new(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid VipId = new("11111111-1111-1111-1111-111111111111");

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task SeedTicketAsync(ApplicationDbContext context, int remaining)
    {
        context.TicketTypes.Add(new TicketType
        {
            Id = VipId,
            Name = "VIP",
            Price = 2_000_000m,
            TotalQuantity = 100,
            RemainingQuantity = remaining,
        });
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task Reserve_BroadcastsInventoryUpdate()
    {
        await using var context = CreateContext();
        await SeedTicketAsync(context, remaining: 100);
        var notifier = new FakeInventoryNotifier();
        var service = new ReservationService(
            context, new ReservationOptions { HoldMinutes = 5 }, new StubTimeProvider(Now), notifier);

        await service.ReserveAsync(new ReserveTicketRequest(VipId, 3), Guid.NewGuid());

        Assert.Contains((VipId, 97), notifier.InventoryUpdates);
    }

    [Fact]
    public async Task Expire_BroadcastsReservationExpired_AndInventoryUpdate()
    {
        await using var context = CreateContext();
        await SeedTicketAsync(context, remaining: 90);
        var reservation = new Reservation
        {
            UserId = Guid.NewGuid(),
            TicketTypeId = VipId,
            Quantity = 3,
            Status = ReservationStatus.Reserved,
            ReservedAt = Now.UtcDateTime.AddMinutes(-6),
            ExpiresAt = Now.UtcDateTime.AddMinutes(-1),
        };
        context.Reservations.Add(reservation);
        await context.SaveChangesAsync();

        var notifier = new FakeInventoryNotifier();
        var service = new ReservationService(
            context, new ReservationOptions { HoldMinutes = 5 }, new StubTimeProvider(Now), notifier);

        await service.ExpireDueReservationsAsync();

        Assert.Contains(reservation.Id, notifier.Expired);
        Assert.Contains((VipId, 93), notifier.InventoryUpdates);
    }

    [Fact]
    public async Task Pay_BroadcastsTicketSold()
    {
        var userId = Guid.NewGuid();
        await using var context = CreateContext();
        await SeedTicketAsync(context, remaining: 97);
        var reservation = new Reservation
        {
            UserId = userId,
            TicketTypeId = VipId,
            Quantity = 3,
            Status = ReservationStatus.Reserved,
            ReservedAt = Now.UtcDateTime,
            ExpiresAt = Now.UtcDateTime.AddMinutes(5),
        };
        context.Reservations.Add(reservation);
        await context.SaveChangesAsync();

        var notifier = new FakeInventoryNotifier();
        var service = new PaymentService(context, new StubTimeProvider(Now), notifier);

        await service.PayAsync(new CreatePaymentRequest(reservation.Id), userId);

        Assert.Contains((VipId, 3), notifier.Sold);
    }
}
