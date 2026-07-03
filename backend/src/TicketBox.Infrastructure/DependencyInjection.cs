using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TicketBox.Core.Interfaces;
using TicketBox.Core.Reservations;
using TicketBox.Infrastructure.BackgroundServices;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Repositories;
using TicketBox.Infrastructure.Services;

namespace TicketBox.Infrastructure;

/// <summary>
/// Registers Infrastructure-layer services (persistence, background services, etc.).
/// Keeping registration here preserves Clean Architecture boundaries: the API depends on this
/// extension method instead of knowing about concrete implementations.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var useInMemoryDatabase = configuration.GetValue<bool>("Testing:UseInMemoryDatabase");
        var inMemoryDatabaseName = configuration["Testing:InMemoryDatabaseName"] ?? "TicketBoxTests";

        services.AddDbContext<ApplicationDbContext>(options =>
        {
            if (useInMemoryDatabase)
            {
                // Integration tests run against an isolated in-memory store (Phase 15).
                options.UseInMemoryDatabase(inMemoryDatabaseName);
            }
            else
            {
                options.UseSqlServer(
                    connectionString,
                    // Retry on transient SQL errors so bursty traffic doesn't fail on connection blips.
                    sql => sql.EnableRetryOnFailure());
            }
        });

        // Open generic registration so any BaseEntity gets a repository without per-type wiring.
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        // Reservation policy from configuration, exposed as a plain singleton for the service.
        services.Configure<ReservationOptions>(configuration.GetSection(ReservationOptions.SectionName));
        services.AddSingleton(sp =>
            sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ReservationOptions>>().Value);

        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IDashboardService, DashboardService>();

        // Periodically releases expired holds back to inventory (spec §14 Background Services).
        if (!configuration.GetValue<bool>("Testing:DisableBackgroundWorkers"))
        {
            services.AddHostedService<ReservationCleanupWorker>();
        }

        return services;
    }
}
