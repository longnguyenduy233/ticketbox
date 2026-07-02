using Microsoft.EntityFrameworkCore;

namespace TicketBox.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for TicketBox. Entity sets (TicketTypes, Reservations, Orders)
/// are introduced in Phase 2; this context is registered now so migrations and DI work end to end.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all IEntityTypeConfiguration<T> definitions from this assembly.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
