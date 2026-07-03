using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Core.Enums;
using TicketBox.Core.Exceptions;
using TicketBox.Core.Reservations;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Services;
using Xunit;

namespace TicketBox.UnitTests.Services;

public class ReservationServiceTests
{
    private sealed class StubTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly DateTimeOffset Now =
        new(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

    private static async Task<ApplicationDbContext> CreateContextAsync(int vipRemaining = 100)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options);
        context.TicketTypes.Add(new TicketType
        {
            Id = VipId,
            Name = "VIP",
            Price = 2_000_000m,
            TotalQuantity = 100,
            RemainingQuantity = vipRemaining,
        });
        await context.SaveChangesAsync();
        return context;
    }

    private static readonly Guid VipId = new("11111111-1111-1111-1111-111111111111");

    private static ReservationService CreateService(
        ApplicationDbContext context,
        int maxQuantity = 10) =>
        new(
            context,
            new ReservationOptions { HoldMinutes = 5, MaxQuantityPerReservation = maxQuantity },
            new StubTimeProvider(Now));

    [Fact]
    public async Task ReserveAsync_CreatesReservation_ReducesInventory_AndSetsFiveMinuteExpiry()
    {
        await using var context = await CreateContextAsync(vipRemaining: 100);
        var service = CreateService(context);
        var userId = Guid.NewGuid();

        var result = await service.ReserveAsync(new ReserveTicketRequest(VipId, 3), userId);

        Assert.NotEqual(Guid.Empty, result.ReservationId);
        Assert.Equal(userId, result.UserId);
        Assert.Equal(3, result.Quantity);
        Assert.Equal("Reserved", result.Status);
        // Expiry is exactly 5 minutes after the (stubbed) reservation time.
        Assert.Equal(Now.UtcDateTime, result.ReservedAt);
        Assert.Equal(Now.UtcDateTime.AddMinutes(5), result.ExpiresAt);
        Assert.Equal(6_000_000m, result.TotalPrice);

        var vip = await context.TicketTypes.FindAsync(VipId);
        Assert.Equal(97, vip!.RemainingQuantity);

        Assert.Equal(1, await context.Reservations.CountAsync());
    }

    [Fact]
    public async Task ReserveAsync_WhenNotEnoughRemaining_ThrowsInsufficientInventory_AndDoesNotChangeInventory()
    {
        await using var context = await CreateContextAsync(vipRemaining: 2);
        var service = CreateService(context);

        await Assert.ThrowsAsync<InsufficientInventoryException>(() =>
            service.ReserveAsync(new ReserveTicketRequest(VipId, 3), Guid.NewGuid()));

        var vip = await context.TicketTypes.FindAsync(VipId);
        Assert.Equal(2, vip!.RemainingQuantity);
        Assert.Equal(0, await context.Reservations.CountAsync());
    }

    [Fact]
    public async Task ReserveAsync_WhenSoldOut_ThrowsInsufficientInventory()
    {
        await using var context = await CreateContextAsync(vipRemaining: 0);
        var service = CreateService(context);

        await Assert.ThrowsAsync<InsufficientInventoryException>(() =>
            service.ReserveAsync(new ReserveTicketRequest(VipId, 1), Guid.NewGuid()));
    }

    [Fact]
    public async Task ReserveAsync_WhenTicketTypeMissing_ThrowsNotFound()
    {
        await using var context = await CreateContextAsync();
        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.ReserveAsync(new ReserveTicketRequest(Guid.NewGuid(), 1), Guid.NewGuid()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ReserveAsync_WhenQuantityNotPositive_ThrowsValidation(int quantity)
    {
        await using var context = await CreateContextAsync();
        var service = CreateService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ReserveAsync(new ReserveTicketRequest(VipId, quantity), Guid.NewGuid()));
    }

    [Fact]
    public async Task ReserveAsync_WhenQuantityExceedsMax_ThrowsValidation()
    {
        await using var context = await CreateContextAsync();
        var service = CreateService(context, maxQuantity: 5);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ReserveAsync(new ReserveTicketRequest(VipId, 6), Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsReservation_WithTicketTypeName()
    {
        await using var context = await CreateContextAsync();
        var service = CreateService(context);
        var created = await service.ReserveAsync(new ReserveTicketRequest(VipId, 2), Guid.NewGuid());

        var fetched = await service.GetByIdAsync(created.ReservationId);

        Assert.NotNull(fetched);
        Assert.Equal("VIP", fetched!.TicketTypeName);
        Assert.Equal(2, fetched.Quantity);
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ReturnsNull()
    {
        await using var context = await CreateContextAsync();
        var service = CreateService(context);

        Assert.Null(await service.GetByIdAsync(Guid.NewGuid()));
    }
}
