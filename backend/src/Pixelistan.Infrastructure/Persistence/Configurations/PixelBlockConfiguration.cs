using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pixelistan.Domain.Entities;
using Pixelistan.Domain.Enums;

namespace Pixelistan.Infrastructure.Persistence.Configurations;

public class PixelBlockConfiguration : IEntityTypeConfiguration<PixelBlock>
{
    public void Configure(EntityTypeBuilder<PixelBlock> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Title).IsRequired().HasMaxLength(100);
        builder.Property(b => b.Url).HasMaxLength(2048);
        builder.Property(b => b.Status).HasConversion<string>().HasDefaultValue(PixelBlockStatus.PendingModeration);
        builder.Property(b => b.PurchasePrice).HasPrecision(10, 2);

        builder.HasIndex(b => new { b.X, b.Y });
        builder.HasIndex(b => b.Status);
        builder.HasIndex(b => b.OwnerId);

        builder.HasOne(b => b.Owner)
               .WithMany(u => u.PixelBlocks)
               .HasForeignKey(b => b.OwnerId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
