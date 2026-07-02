using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TicketBox.Core.Entities;

namespace TicketBox.Infrastructure.Persistence.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("Reservations");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Quantity)
            .IsRequired();

        // Persist status as readable text rather than an int for easier inspection/debugging.
        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(r => r.ReservedAt).IsRequired();
        builder.Property(r => r.ExpiresAt).IsRequired();

        builder.Property(r => r.RowVersion)
            .IsRowVersion();

        // Many reservations per ticket type. Restrict delete so inventory rows can't be removed
        // while reservations reference them.
        builder.HasOne(r => r.TicketType)
            .WithMany(t => t.Reservations)
            .HasForeignKey(r => r.TicketTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // The cleanup worker scans for active, expired reservations; index those columns.
        builder.HasIndex(r => new { r.Status, r.ExpiresAt });
    }
}
