using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Core.Enums;
using TicketBox.Core.Events;
using TicketBox.Core.Exceptions;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Payments;
using TicketBox.Core.Reservations;
using TicketBox.Core.Services;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Persistence.Configurations;
using TicketBox.Infrastructure.Repositories;
using TicketBox.Infrastructure.Services;
using Xunit;

namespace TicketBox.UnitTests.HighConcurrency;

/// <summary>
/// Phase 16 — end-to-end validation that the system satisfies the core business requirements
/// from the spec acceptance criteria (§18).
/// </summary>
[Trait("Category", "HighConcurrency")]
public class EndToEndValidationTests
{
    private sealed class StubTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeInventoryNotifier : IInventoryNotifier
    {
        public int InventoryUpdateCount { get; private set; }
        public int ExpiredCount { get; private set; }
        public int SoldCount { get; private set; }

        public Task TicketInventoryUpdatedAsync(Guid ticketTypeId, int remainingQuantity, CancellationToken cancellationToken = default)
        {
            InventoryUpdateCount++;
            return Task.CompletedTask;
        }

        public Task ReservationExpiredAsync(Guid reservationId, CancellationToken cancellationToken = default)
        {
            ExpiredCount++;
            return Task.CompletedTask;
        }

        public Task TicketSoldAsync(Guid ticketTypeId, int soldQuantity, CancellationToken cancellationToken = default)
        {
            SoldCount++;
            return Task.CompletedTask;
        }
    }

    private static readonly DateTimeOffset SaleOpen =
        new(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly EventInfo EventInfo = new()
    {
        Title = "TicketBox Live Concert 2026",
        Description = "Desc",
        Venue = "Arena",
        SaleStartTimeUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
    };

    [Fact]
    public async Task MaximumFiveHundredTickets_CannotSellMoreThanTotalInventory()
    {
        await using var context = CreateContext(totalRemaining: 2);
        var userId = Guid.NewGuid();
        var reservationService = CreateReservationService(context);
        var paymentService = CreatePaymentService(context);

        var first = await reservationService.ReserveAsync(
            new ReserveTicketRequest(TicketTypeConfiguration.StandardId, 2), userId);
        await paymentService.PayAsync(new CreatePaymentRequest(first.ReservationId), userId);

        await Assert.ThrowsAsync<InsufficientInventoryException>(() =>
            reservationService.ReserveAsync(
                new ReserveTicketRequest(TicketTypeConfiguration.StandardId, 1),
                Guid.NewGuid()));

        var sold = await context.Reservations
            .Where(r => r.Status == ReservationStatus.Completed)
            .SumAsync(r => r.Quantity);
        Assert.Equal(2, sold);
    }

    [Fact]
    public async Task Reservations_AreHeldExclusivelyForFiveMinutes()
    {
        await using var context = CreateContext();
        var service = CreateReservationService(context);

        var result = await service.ReserveAsync(
            new ReserveTicketRequest(TicketTypeConfiguration.StandardId, 1),
            Guid.NewGuid());

        Assert.Equal(SaleOpen.UtcDateTime.AddMinutes(5), result.ExpiresAt);
        Assert.Equal("Reserved", result.Status);
    }

    [Fact]
    public async Task RealTimeInventory_BroadcastsOnReserveExpireAndPay()
    {
        var notifier = new FakeInventoryNotifier();
        await using var context = CreateContext();
        var userId = Guid.NewGuid();
        var reservationService = CreateReservationService(context, notifier);
        var paymentService = CreatePaymentService(context, notifier);

        var reservation = await reservationService.ReserveAsync(
            new ReserveTicketRequest(TicketTypeConfiguration.StandardId, 2), userId);
        Assert.True(notifier.InventoryUpdateCount >= 1);

        // Simulate hold expiry and cleanup broadcast.
        var expired = await context.Reservations.FindAsync(reservation.ReservationId);
        expired!.ExpiresAt = SaleOpen.UtcDateTime.AddMinutes(-1);
        await context.SaveChangesAsync();
        await reservationService.ExpireDueReservationsAsync();
        Assert.True(notifier.ExpiredCount >= 1);

        // Fresh reservation + payment broadcasts a sold event.
        var second = await reservationService.ReserveAsync(
            new ReserveTicketRequest(TicketTypeConfiguration.StandardId, 1), userId);
        await paymentService.PayAsync(new CreatePaymentRequest(second.ReservationId), userId);
        Assert.True(notifier.SoldCount >= 1);
    }

    [Fact]
    public async Task AdminDashboard_ReflectsLiveSalesReservationsAndRevenue()
    {
        await using var context = CreateContext(totalRemaining: 10);
        var userId = Guid.NewGuid();
        var reservationService = CreateReservationService(context);
        var paymentService = CreatePaymentService(context);
        var dashboard = new DashboardService(context);

        await reservationService.ReserveAsync(
            new ReserveTicketRequest(TicketTypeConfiguration.StandardId, 3), userId);
        var activeHold = await reservationService.ReserveAsync(
            new ReserveTicketRequest(TicketTypeConfiguration.StandardId, 2), Guid.NewGuid());

        var afterReserve = await dashboard.GetStatsAsync();
        Assert.Equal(5, afterReserve.ReservedTickets);
        Assert.Equal(2, afterReserve.ActiveReservations.Count);

        var paid = await reservationService.ReserveAsync(
            new ReserveTicketRequest(TicketTypeConfiguration.StandardId, 1), userId);
        await paymentService.PayAsync(new CreatePaymentRequest(paid.ReservationId), userId);

        var afterPay = await dashboard.GetStatsAsync();
        Assert.Equal(1, afterPay.SoldTickets);
        Assert.Equal(700_000m, afterPay.TotalRevenue);
        Assert.Contains(afterPay.ActiveReservations, r => r.ReservationId == activeHold.ReservationId);
    }

    [Fact]
    public async Task EventSummary_ReportsFiveHundredTicketCatalog()
    {
        await using var context = CreateFullCatalogContext();
        var eventService = new EventService(
            new GenericRepository<TicketType>(context),
            EventInfo,
            new StubTimeProvider(SaleOpen));

        EventSummary summary = await eventService.GetEventAsync();

        Assert.Equal(500, summary.TotalTickets);
        Assert.Equal(500, summary.RemainingTickets);
        Assert.Equal(BookingStatus.OnSale, summary.BookingStatus);
        Assert.Equal(3, summary.TicketTypes.Count);
    }

    private static ApplicationDbContext CreateContext(int totalRemaining = 50)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options);
        context.TicketTypes.Add(new TicketType
        {
            Id = TicketTypeConfiguration.StandardId,
            Name = "Standard",
            Price = 700_000m,
            TotalQuantity = totalRemaining,
            RemainingQuantity = totalRemaining,
        });
        context.SaveChanges();
        return context;
    }

    private static ApplicationDbContext CreateFullCatalogContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options);
        context.TicketTypes.AddRange(
            new TicketType
            {
                Id = TicketTypeConfiguration.VipId,
                Name = "VIP",
                Price = 2_000_000m,
                TotalQuantity = 100,
                RemainingQuantity = 100,
            },
            new TicketType
            {
                Id = TicketTypeConfiguration.PremiumId,
                Name = "Premium",
                Price = 1_200_000m,
                TotalQuantity = 150,
                RemainingQuantity = 150,
            },
            new TicketType
            {
                Id = TicketTypeConfiguration.StandardId,
                Name = "Standard",
                Price = 700_000m,
                TotalQuantity = 250,
                RemainingQuantity = 250,
            });
        context.SaveChanges();
        return context;
    }

    private static ReservationService CreateReservationService(
        ApplicationDbContext context,
        IInventoryNotifier? notifier = null) =>
        new(
            context,
            new ReservationOptions { HoldMinutes = 5, MaxQuantityPerReservation = 10 },
            new StubTimeProvider(SaleOpen),
            notifier);

    private static PaymentService CreatePaymentService(
        ApplicationDbContext context,
        IInventoryNotifier? notifier = null) =>
        new(context, new StubTimeProvider(SaleOpen), notifier);
}
