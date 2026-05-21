using Microsoft.EntityFrameworkCore;
using Pixelistan.Domain.Entities;

namespace Pixelistan.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<PixelBlock> PixelBlocks => Set<PixelBlock>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Upload> Uploads => Set<Upload>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<PricingZone> PricingZones => Set<PricingZone>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
