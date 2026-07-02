using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Repositories;
using Xunit;

namespace TicketBox.UnitTests.Repositories;

public class GenericRepositoryTests
{
    // Fresh in-memory database per test so cases stay isolated.
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = CreateContext();
        context.TicketTypes.AddRange(
            new TicketType { Name = "VIP", Price = 2_000_000m, TotalQuantity = 100, RemainingQuantity = 100 },
            new TicketType { Name = "Premium", Price = 1_200_000m, TotalQuantity = 150, RemainingQuantity = 150 },
            new TicketType { Name = "Standard", Price = 700_000m, TotalQuantity = 250, RemainingQuantity = 250 });
        await context.SaveChangesAsync();
        return context;
    }

    [Fact]
    public async Task AddAsync_And_GetByIdAsync_PersistsAndRetrievesEntity()
    {
        await using var context = CreateContext();
        var repo = new GenericRepository<TicketType>(context);
        var entity = new TicketType { Name = "VIP", Price = 2_000_000m, TotalQuantity = 100, RemainingQuantity = 100 };

        await repo.AddAsync(entity);
        await repo.SaveChangesAsync();

        var fetched = await repo.GetByIdAsync(entity.Id);
        Assert.NotNull(fetched);
        Assert.Equal("VIP", fetched!.Name);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsEveryEntity()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new GenericRepository<TicketType>(context);

        var all = await repo.GetAllAsync();

        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task Update_ModifiesExistingEntity()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new GenericRepository<TicketType>(context);
        var vip = (await repo.GetAllAsync()).First(t => t.Name == "VIP");

        vip.RemainingQuantity = 99;
        repo.Update(vip);
        await repo.SaveChangesAsync();

        var reloaded = await repo.GetByIdAsync(vip.Id);
        Assert.Equal(99, reloaded!.RemainingQuantity);
    }

    [Fact]
    public async Task Delete_RemovesEntity()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new GenericRepository<TicketType>(context);
        var standard = (await repo.GetAllAsync()).First(t => t.Name == "Standard");

        repo.Delete(standard);
        await repo.SaveChangesAsync();

        Assert.Null(await repo.GetByIdAsync(standard.Id));
        Assert.Equal(2, (await repo.GetAllAsync()).Count);
    }

    [Fact]
    public async Task ListAsync_AppliesFilteringAndSorting()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new GenericRepository<TicketType>(context);

        // Filter: remaining >= 150 (Premium, Standard); sorted ascending by price.
        var result = await repo.ListAsync(new TicketTypesWithMinRemainingSpec(150));

        Assert.Equal(2, result.Count);
        Assert.Equal("Standard", result[0].Name); // 700k
        Assert.Equal("Premium", result[1].Name); // 1.2m
    }

    [Fact]
    public async Task ListAsync_AppliesPaging()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new GenericRepository<TicketType>(context);

        // Ordered by price asc: [Standard, Premium, VIP]; skip 1 take 1 => Premium.
        var page = await repo.ListAsync(new PagedTicketTypesSpec(skip: 1, take: 1));

        Assert.Single(page);
        Assert.Equal("Premium", page[0].Name);
    }

    [Fact]
    public async Task CountAsync_IgnoresPagingButHonorsFilter()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new GenericRepository<TicketType>(context);

        var count = await repo.CountAsync(new PagedTicketTypesSpec(skip: 1, take: 1));

        // Paging is ignored for counts; no filter => all 3 rows.
        Assert.Equal(3, count);
    }

    [Fact]
    public async Task GetEntityWithSpecAsync_LoadsIncludedNavigation()
    {
        await using var context = await CreateSeededContextAsync();
        var ticketRepo = new GenericRepository<TicketType>(context);
        var vip = (await ticketRepo.GetAllAsync()).First(t => t.Name == "VIP");

        var userId = Guid.NewGuid();
        var reservationRepo = new GenericRepository<Reservation>(context);
        await reservationRepo.AddAsync(new Reservation
        {
            UserId = userId,
            TicketTypeId = vip.Id,
            Quantity = 2,
            ReservedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(5),
        });
        await reservationRepo.SaveChangesAsync();

        var reservation = await reservationRepo.GetEntityWithSpecAsync(new ReservationsForUserSpec(userId));

        Assert.NotNull(reservation);
        // Include should have eager-loaded the related ticket type.
        Assert.NotNull(reservation!.TicketType);
        Assert.Equal("VIP", reservation.TicketType!.Name);
    }
}
