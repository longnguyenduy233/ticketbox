using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Core.Enums;
using TicketBox.Core.Events;
using TicketBox.Core.Services;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Repositories;
using Xunit;

namespace TicketBox.UnitTests.Services;

public class EventServiceTests
{
    // Fixed-clock TimeProvider so booking-status logic is deterministic.
    private sealed class StubTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly EventInfo SampleEvent = new()
    {
        Title = "Concert",
        Description = "Desc",
        Venue = "Arena",
        SaleStartTimeUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
    };

    private static async Task<ApplicationDbContext> CreateContextAsync(bool soldOut = false)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options);
        context.TicketTypes.AddRange(
            new TicketType { Name = "VIP", Price = 2_000_000m, TotalQuantity = 100, RemainingQuantity = soldOut ? 0 : 100 },
            new TicketType { Name = "Premium", Price = 1_200_000m, TotalQuantity = 150, RemainingQuantity = soldOut ? 0 : 150 },
            new TicketType { Name = "Standard", Price = 700_000m, TotalQuantity = 250, RemainingQuantity = soldOut ? 0 : 250 });
        await context.SaveChangesAsync();
        return context;
    }

    private static EventService CreateService(ApplicationDbContext context, DateTimeOffset now)
    {
        var repo = new GenericRepository<TicketType>(context);
        return new EventService(repo, SampleEvent, new StubTimeProvider(now));
    }

    [Fact]
    public async Task GetEventAsync_ReturnsAggregatedTotals_AndTicketTypesOrderedByPriceDescending()
    {
        await using var context = await CreateContextAsync();
        var service = CreateService(context, new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero));

        var result = await service.GetEventAsync();

        Assert.Equal(500, result.TotalTickets);
        Assert.Equal(500, result.RemainingTickets);
        Assert.Equal(3, result.TicketTypes.Count);
        Assert.Equal("VIP", result.TicketTypes[0].Name); // most expensive first
        Assert.Equal("Standard", result.TicketTypes[^1].Name);
        Assert.Equal("Concert", result.Title);
    }

    [Fact]
    public async Task GetEventAsync_WhenSaleOpenAndTicketsRemain_IsOnSale()
    {
        await using var context = await CreateContextAsync();
        var service = CreateService(context, new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero));

        var result = await service.GetEventAsync();

        Assert.Equal(BookingStatus.OnSale, result.BookingStatus);
    }

    [Fact]
    public async Task GetEventAsync_BeforeSaleStart_IsNotYetOpen()
    {
        await using var context = await CreateContextAsync();
        // Clock is before the configured sale start time.
        var service = CreateService(context, new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero));

        var result = await service.GetEventAsync();

        Assert.Equal(BookingStatus.NotYetOpen, result.BookingStatus);
    }

    [Fact]
    public async Task GetEventAsync_WhenSaleOpenButNoInventory_IsSoldOut()
    {
        await using var context = await CreateContextAsync(soldOut: true);
        var service = CreateService(context, new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero));

        var result = await service.GetEventAsync();

        Assert.Equal(BookingStatus.SoldOut, result.BookingStatus);
        Assert.Equal(0, result.RemainingTickets);
    }
}
