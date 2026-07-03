using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TicketBox.Core.Entities;
using TicketBox.Core.Interfaces;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Persistence.Configurations;

namespace TicketBox.UnitTests.Integration;

/// <summary>
/// Test host for end-to-end API flows. Uses an in-memory database, pins time so sales are open
/// and reservations have not expired, and disables the cleanup worker so sweeps do not interfere
/// with deterministic assertions.
/// </summary>
public sealed class TicketBoxWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public DateTimeOffset FixedNow { get; } = new(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

    public Guid UserId { get; } = Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Testing:UseInMemoryDatabase"] = "true",
                ["Testing:InMemoryDatabaseName"] = Guid.NewGuid().ToString(),
                ["Testing:DisableBackgroundWorkers"] = "true",
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new StubTimeProvider(FixedNow));

            services.RemoveAll<IInventoryNotifier>();
            services.AddSingleton<IInventoryNotifier, NoOpInventoryNotifier>();
        });
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();

        // Clear migration seed data so each test run starts from a known 500-ticket inventory.
        db.TicketTypes.RemoveRange(await db.TicketTypes.ToListAsync());
        await db.SaveChangesAsync();

        db.TicketTypes.AddRange(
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

        await db.SaveChangesAsync();
    }

    public new Task DisposeAsync() => Task.CompletedTask;

    private sealed class StubTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class NoOpInventoryNotifier : IInventoryNotifier
    {
        public Task TicketInventoryUpdatedAsync(Guid ticketTypeId, int remainingQuantity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task ReservationExpiredAsync(Guid reservationId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task TicketSoldAsync(Guid ticketTypeId, int soldQuantity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
