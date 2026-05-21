using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pixelistan.Domain.Entities;
using Pixelistan.Domain.Enums;

namespace Pixelistan.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Amount).HasPrecision(10, 2);
        builder.Property(p => p.Status).HasConversion<string>().HasDefaultValue(PaymentStatus.Pending);
        builder.Property(p => p.Provider).IsRequired().HasMaxLength(50);
        builder.HasOne(p => p.Purchase).WithOne(pur => pur.Payment).HasForeignKey<Payment>(p => p.PurchaseId).OnDelete(DeleteBehavior.Cascade);
    }
}
