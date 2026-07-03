using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Core.Enums;
using TicketBox.Core.Exceptions;
using TicketBox.Core.Payments;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Services;
using Xunit;

namespace TicketBox.UnitTests.Services;

public class PaymentServiceTests
{
    private sealed class StubTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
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

    private static PaymentService CreateService(ApplicationDbContext context) =>
        new(context, new StubTimeProvider(Now));

    private static async Task<Reservation> SeedReservationAsync(
        ApplicationDbContext context,
        Guid userId,
        ReservationStatus status = ReservationStatus.Reserved,
        DateTime? expiresAt = null,
        int quantity = 2)
    {
        context.TicketTypes.Add(new TicketType
        {
            Id = VipId,
            Name = "VIP",
            Price = 2_000_000m,
            TotalQuantity = 100,
            RemainingQuantity = 98,
        });

        var reservation = new Reservation
        {
            UserId = userId,
            TicketTypeId = VipId,
            Quantity = quantity,
            Status = status,
            ReservedAt = Now.UtcDateTime,
            ExpiresAt = expiresAt ?? Now.UtcDateTime.AddMinutes(5),
        };
        context.Reservations.Add(reservation);
        await context.SaveChangesAsync();
        return reservation;
    }

    [Fact]
    public async Task PayAsync_CreatesOrder_AndCompletesReservation()
    {
        var userId = Guid.NewGuid();
        await using var context = CreateContext();
        var reservation = await SeedReservationAsync(context, userId, quantity: 2);
        var service = CreateService(context);

        var result = await service.PayAsync(new CreatePaymentRequest(reservation.Id), userId);

        Assert.NotEqual(Guid.Empty, result.OrderId);
        Assert.Equal(reservation.Id, result.ReservationId);
        Assert.Equal("VIP", result.TicketTypeName);
        Assert.Equal(4_000_000m, result.TotalAmount);
        Assert.Equal("Success", result.PaymentStatus);
        Assert.Equal(Now.UtcDateTime, result.PurchasedAt);

        var reloaded = await context.Reservations.FindAsync(reservation.Id);
        Assert.Equal(ReservationStatus.Completed, reloaded!.Status);
        Assert.Equal(1, await context.Orders.CountAsync());
    }

    [Fact]
    public async Task PayAsync_CalledTwice_IsIdempotent_NoDuplicateOrder()
    {
        var userId = Guid.NewGuid();
        await using var context = CreateContext();
        var reservation = await SeedReservationAsync(context, userId);
        var service = CreateService(context);

        var first = await service.PayAsync(new CreatePaymentRequest(reservation.Id), userId);
        var second = await service.PayAsync(new CreatePaymentRequest(reservation.Id), userId);

        Assert.Equal(first.OrderId, second.OrderId);
        Assert.Equal(1, await context.Orders.CountAsync());
    }

    [Fact]
    public async Task PayAsync_WhenReservationExpired_Throws_AndCreatesNoOrder()
    {
        var userId = Guid.NewGuid();
        await using var context = CreateContext();
        var reservation = await SeedReservationAsync(
            context, userId, expiresAt: Now.UtcDateTime.AddMinutes(-1));
        var service = CreateService(context);

        await Assert.ThrowsAsync<ReservationExpiredException>(() =>
            service.PayAsync(new CreatePaymentRequest(reservation.Id), userId));

        Assert.Equal(0, await context.Orders.CountAsync());
    }

    [Fact]
    public async Task PayAsync_WhenReservationStatusExpired_Throws()
    {
        var userId = Guid.NewGuid();
        await using var context = CreateContext();
        var reservation = await SeedReservationAsync(context, userId, status: ReservationStatus.Expired);
        var service = CreateService(context);

        await Assert.ThrowsAsync<ReservationExpiredException>(() =>
            service.PayAsync(new CreatePaymentRequest(reservation.Id), userId));
    }

    [Fact]
    public async Task PayAsync_WhenReservationMissing_ThrowsNotFound()
    {
        await using var context = CreateContext();
        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.PayAsync(new CreatePaymentRequest(Guid.NewGuid()), Guid.NewGuid()));
    }

    [Fact]
    public async Task PayAsync_WhenCallerIsNotOwner_ThrowsValidation()
    {
        var owner = Guid.NewGuid();
        await using var context = CreateContext();
        var reservation = await SeedReservationAsync(context, owner);
        var service = CreateService(context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.PayAsync(new CreatePaymentRequest(reservation.Id), Guid.NewGuid()));

        Assert.Equal(0, await context.Orders.CountAsync());
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsOrder_WhenExists_AndNull_WhenMissing()
    {
        var userId = Guid.NewGuid();
        await using var context = CreateContext();
        var reservation = await SeedReservationAsync(context, userId);
        var service = CreateService(context);
        var paid = await service.PayAsync(new CreatePaymentRequest(reservation.Id), userId);

        var fetched = await service.GetByIdAsync(paid.OrderId);
        Assert.NotNull(fetched);
        Assert.Equal(paid.OrderId, fetched!.OrderId);
        Assert.Equal("VIP", fetched.TicketTypeName);

        Assert.Null(await service.GetByIdAsync(Guid.NewGuid()));
    }
}
