using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TicketBox.Core.Interfaces;
using TicketBox.Infrastructure.Persistence;
using TicketBox.Infrastructure.Repositories;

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

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                // Retry on transient SQL errors so bursty traffic doesn't fail on connection blips.
                sql => sql.EnableRetryOnFailure()));

        // Open generic registration so any BaseEntity gets a repository without per-type wiring.
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        return services;
    }
}
