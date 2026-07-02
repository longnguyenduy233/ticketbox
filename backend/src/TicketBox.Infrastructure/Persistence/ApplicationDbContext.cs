using Microsoft.EntityFrameworkCore;
using TicketBox.Core.Entities;

namespace TicketBox.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for TicketBox. Owns the TicketTypes, Reservations, and Orders sets
/// that back the reservation/payment flow.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<TicketType> TicketTypes => Set<TicketType>();

    public DbSet<Reservation> Reservations => Set<Reservation>();

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all IEntityTypeConfiguration<T> definitions from this assembly.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
