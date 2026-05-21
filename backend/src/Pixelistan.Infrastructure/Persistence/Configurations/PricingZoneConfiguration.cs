using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pixelistan.Domain.Entities;

namespace Pixelistan.Infrastructure.Persistence.Configurations;

public class PricingZoneConfiguration : IEntityTypeConfiguration<PricingZone>
{
    public void Configure(EntityTypeBuilder<PricingZone> builder)
    {
        builder.HasKey(z => z.Id);
        builder.Property(z => z.Name).IsRequired().HasMaxLength(100);
        builder.Property(z => z.PriceMultiplier).HasPrecision(4, 2);

        builder.HasData(
            new PricingZone { Id = Guid.Parse("00000000-0000-0000-0000-000000000001"), Name = "Center Premium", X = 400, Y = 400, Width = 200, Height = 200, PriceMultiplier = 2.0m },
            new PricingZone { Id = Guid.Parse("00000000-0000-0000-0000-000000000002"), Name = "Inner Zone", X = 250, Y = 250, Width = 500, Height = 500, PriceMultiplier = 1.5m },
            new PricingZone { Id = Guid.Parse("00000000-0000-0000-0000-000000000003"), Name = "Standard", X = 0, Y = 0, Width = 1000, Height = 1000, PriceMultiplier = 1.0m }
        );
    }
}
