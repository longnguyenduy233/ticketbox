using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Core.Enums;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Services;
using Xunit;

namespace TicketBox.UnitTests.Services;

public class DashboardServiceTests
{
    private static readonly Guid VipId = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid StdId = new("33333333-3333-3333-3333-333333333333");
    private static readonly DateTime Now = new(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc);

    private static ApplicationDbContext CreateContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static Reservation Reservation(Guid ticketTypeId, int qty, ReservationStatus status) =>
        new()
        {
            UserId = Guid.NewGuid(),
            TicketTypeId = ticketTypeId,
            Quantity = qty,
            Status = status,
            ReservedAt = Now,
            ExpiresAt = Now.AddMinutes(5),
        };

    private static async Task SeedAsync(ApplicationDbContext context)
    {
        context.TicketTypes.AddRange(
            new TicketType { Id = VipId, Name = "VIP", Price = 2_000_000m, TotalQuantity = 100, RemainingQuantity = 94 },
            new TicketType { Id = StdId, Name = "Standard", Price = 700_000m, TotalQuantity = 250, RemainingQuantity = 248 });

        // VIP: 2 reserved (active), 4 sold. Standard: 2 sold.
        var vipReserved = Reservation(VipId, 2, ReservationStatus.Reserved);
        var vipSold = Reservation(VipId, 4, ReservationStatus.Completed);
        var stdSold = Reservation(StdId, 2, ReservationStatus.Completed);
        context.Reservations.AddRange(vipReserved, vipSold, stdSold);

        context.Orders.AddRange(
            new Order { ReservationId = vipSold.Id, TotalAmount = 8_000_000m, PaymentStatus = PaymentStatus.Success, PurchasedAt = Now },
            new Order { ReservationId = stdSold.Id, TotalAmount = 1_400_000m, PaymentStatus = PaymentStatus.Success, PurchasedAt = Now });

        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task GetStats_AggregatesTotalsRevenueAndActiveReservations()
    {
        await using var context = CreateContext();
        await SeedAsync(context);
        var service = new DashboardService(context);

        var stats = await service.GetStatsAsync();

        Assert.Equal(350, stats.TotalTickets); // 100 + 250
        Assert.Equal(342, stats.RemainingTickets); // 94 + 248
        Assert.Equal(2, stats.ReservedTickets); // VIP active hold
        Assert.Equal(6, stats.SoldTickets); // 4 VIP + 2 Standard
        Assert.Equal(9_400_000m, stats.TotalRevenue); // 8,000,000 + 1,400,000
    }

    [Fact]
    public async Task GetStats_BreaksDownRevenueByTicketType()
    {
        await using var context = CreateContext();
        await SeedAsync(context);
        var service = new DashboardService(context);

        var stats = await service.GetStatsAsync();

        var vip = stats.TicketTypes.Single(t => t.TicketTypeId == VipId);
        Assert.Equal(2, vip.Reserved);
        Assert.Equal(4, vip.Sold);
        Assert.Equal(8_000_000m, vip.Revenue);

        var std = stats.TicketTypes.Single(t => t.TicketTypeId == StdId);
        Assert.Equal(0, std.Reserved);
        Assert.Equal(2, std.Sold);
        Assert.Equal(1_400_000m, std.Revenue);
    }

    [Fact]
    public async Task GetStats_ListsActiveReservationsOnly()
    {
        await using var context = CreateContext();
        await SeedAsync(context);
        var service = new DashboardService(context);

        var stats = await service.GetStatsAsync();

        Assert.Single(stats.ActiveReservations);
        var active = stats.ActiveReservations[0];
        Assert.Equal("VIP", active.TicketTypeName);
        Assert.Equal(2, active.Quantity);
        Assert.Equal("Reserved", active.Status);
    }

    // Regression: SQL Server datetime2 has no timezone, so a persisted reservation is read back with
    // Kind=Unspecified. The DbContext's UTC value converter must re-tag it so timestamps serialize
    // with a 'Z' and the client countdown doesn't treat them as (earlier) local time and show expired.
    [Fact]
    public async Task GetStats_ReturnsActiveReservationExpiresAtAsUtc()
    {
        var databaseName = Guid.NewGuid().ToString();

        await using (var seedContext = CreateContext(databaseName))
        {
            seedContext.TicketTypes.Add(
                new TicketType { Id = VipId, Name = "VIP", Price = 2_000_000m, TotalQuantity = 100, RemainingQuantity = 98 });
            seedContext.Reservations.Add(new Reservation
            {
                UserId = Guid.NewGuid(),
                TicketTypeId = VipId,
                Quantity = 2,
                Status = ReservationStatus.Reserved,
                ReservedAt = Now,
                // Simulate a timezone-less value coming back from the database.
                ExpiresAt = DateTime.SpecifyKind(Now.AddMinutes(5), DateTimeKind.Unspecified),
            });
            await seedContext.SaveChangesAsync();
        }

        // Fresh context forces materialization through the read-side value converter.
        await using var context = CreateContext(databaseName);
        var service = new DashboardService(context);

        var stats = await service.GetStatsAsync();

        var active = Assert.Single(stats.ActiveReservations);
        Assert.Equal(DateTimeKind.Utc, active.ExpiresAt.Kind);
    }
}
