using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Core.Enums;
using TicketBox.Core.Reservations;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Services;
using Xunit;

namespace TicketBox.UnitTests.Services;

/// <summary>
/// Covers the background cleanup path: expired holds are released back to inventory and marked
/// Expired, active holds are left alone, and releases are idempotent (no double-restore).
/// </summary>
public class ReservationCleanupTests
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

    private static ReservationService CreateService(ApplicationDbContext context) =>
        new(context, new ReservationOptions { HoldMinutes = 5 }, new StubTimeProvider(Now));

    private static async Task<TicketType> SeedAsync(ApplicationDbContext context, int remaining)
    {
        var ticketType = new TicketType
        {
            Id = VipId,
            Name = "VIP",
            Price = 2_000_000m,
            TotalQuantity = 100,
            RemainingQuantity = remaining,
        };
        context.TicketTypes.Add(ticketType);
        await context.SaveChangesAsync();
        return ticketType;
    }

    private static Reservation NewReservation(ReservationStatus status, DateTime expiresAt, int quantity = 3) =>
        new()
        {
            UserId = Guid.NewGuid(),
            TicketTypeId = VipId,
            Quantity = quantity,
            Status = status,
            ReservedAt = expiresAt.AddMinutes(-5),
            ExpiresAt = expiresAt,
        };

    [Fact]
    public async Task ExpireDueReservations_ReleasesInventory_AndMarksExpired()
    {
        await using var context = CreateContext();
        await SeedAsync(context, remaining: 90);
        // Held 3 tickets and the window elapsed one minute ago.
        var reservation = NewReservation(ReservationStatus.Reserved, Now.UtcDateTime.AddMinutes(-1), quantity: 3);
        context.Reservations.Add(reservation);
        await context.SaveChangesAsync();

        var expired = await CreateService(context).ExpireDueReservationsAsync();

        Assert.Equal(1, expired);
        var vip = await context.TicketTypes.FindAsync(VipId);
        Assert.Equal(93, vip!.RemainingQuantity);
        var reloaded = await context.Reservations.FindAsync(reservation.Id);
        Assert.Equal(ReservationStatus.Expired, reloaded!.Status);
    }

    [Fact]
    public async Task ExpireDueReservations_LeavesActiveHoldsUntouched()
    {
        await using var context = CreateContext();
        await SeedAsync(context, remaining: 90);
        // Still valid: expires in the future.
        context.Reservations.Add(NewReservation(ReservationStatus.Reserved, Now.UtcDateTime.AddMinutes(3)));
        await context.SaveChangesAsync();

        var expired = await CreateService(context).ExpireDueReservationsAsync();

        Assert.Equal(0, expired);
        var vip = await context.TicketTypes.FindAsync(VipId);
        Assert.Equal(90, vip!.RemainingQuantity);
    }

    [Fact]
    public async Task ExpireDueReservations_DoesNotTouchCompletedOrAlreadyExpired()
    {
        await using var context = CreateContext();
        await SeedAsync(context, remaining: 90);
        context.Reservations.Add(NewReservation(ReservationStatus.Completed, Now.UtcDateTime.AddMinutes(-1)));
        context.Reservations.Add(NewReservation(ReservationStatus.Expired, Now.UtcDateTime.AddMinutes(-1)));
        await context.SaveChangesAsync();

        var expired = await CreateService(context).ExpireDueReservationsAsync();

        Assert.Equal(0, expired);
        var vip = await context.TicketTypes.FindAsync(VipId);
        Assert.Equal(90, vip!.RemainingQuantity);
    }

    [Fact]
    public async Task ExpireDueReservations_IsIdempotent_NoDuplicateRelease()
    {
        await using var context = CreateContext();
        await SeedAsync(context, remaining: 90);
        context.Reservations.Add(NewReservation(ReservationStatus.Reserved, Now.UtcDateTime.AddMinutes(-1), quantity: 4));
        await context.SaveChangesAsync();
        var service = CreateService(context);

        var first = await service.ExpireDueReservationsAsync();
        var second = await service.ExpireDueReservationsAsync();

        Assert.Equal(1, first);
        Assert.Equal(0, second);
        // Inventory restored exactly once (90 + 4), not twice.
        var vip = await context.TicketTypes.FindAsync(VipId);
        Assert.Equal(94, vip!.RemainingQuantity);
    }

    [Fact]
    public async Task ExpireDueReservations_ReleasesMultipleDueHolds()
    {
        await using var context = CreateContext();
        await SeedAsync(context, remaining: 90);
        context.Reservations.Add(NewReservation(ReservationStatus.Reserved, Now.UtcDateTime.AddMinutes(-1), quantity: 2));
        context.Reservations.Add(NewReservation(ReservationStatus.Reserved, Now.UtcDateTime.AddSeconds(-1), quantity: 3));
        await context.SaveChangesAsync();

        var expired = await CreateService(context).ExpireDueReservationsAsync();

        Assert.Equal(2, expired);
        var vip = await context.TicketTypes.FindAsync(VipId);
        Assert.Equal(95, vip!.RemainingQuantity);
    }
}
