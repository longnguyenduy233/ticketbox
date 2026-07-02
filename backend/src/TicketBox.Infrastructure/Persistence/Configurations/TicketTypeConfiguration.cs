using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TicketBox.Core.Entities;

namespace TicketBox.Infrastructure.Persistence.Configurations;

public class TicketTypeConfiguration : IEntityTypeConfiguration<TicketType>
{
    // Deterministic ids so seed data is stable across migrations and environments.
    public static readonly Guid VipId = new("11111111-1111-1111-1111-111111111111");
    public static readonly Guid PremiumId = new("22222222-2222-2222-2222-222222222222");
    public static readonly Guid StandardId = new("33333333-3333-3333-3333-333333333333");

    public void Configure(EntityTypeBuilder<TicketType> builder)
    {
        builder.ToTable("TicketTypes");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.Price)
            .HasColumnType("decimal(18,2)");

        // Optimistic concurrency token guarding RemainingQuantity against concurrent reservations.
        builder.Property(t => t.RowVersion)
            .IsRowVersion();

        // Seed the 500-ticket inventory required by the spec (VIP 100 + Premium 150 + Standard 250).
        builder.HasData(
            new TicketType
            {
                Id = VipId,
                Name = "VIP",
                Price = 2_000_000m,
                TotalQuantity = 100,
                RemainingQuantity = 100,
            },
            new TicketType
            {
                Id = PremiumId,
                Name = "Premium",
                Price = 1_200_000m,
                TotalQuantity = 150,
                RemainingQuantity = 150,
            },
            new TicketType
            {
                Id = StandardId,
                Name = "Standard",
                Price = 700_000m,
                TotalQuantity = 250,
                RemainingQuantity = 250,
            });
    }
}
