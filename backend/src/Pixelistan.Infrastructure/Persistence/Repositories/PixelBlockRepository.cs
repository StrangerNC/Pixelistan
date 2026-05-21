using Microsoft.EntityFrameworkCore;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Entities;
using Pixelistan.Domain.Enums;

namespace Pixelistan.Infrastructure.Persistence.Repositories;

public class PixelBlockRepository(AppDbContext db) : IPixelBlockRepository
{
    public Task<PixelBlock?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.PixelBlocks.Include(b => b.Owner).FirstOrDefaultAsync(b => b.Id == id, ct);

    public async Task<IReadOnlyList<PixelBlock>> GetByViewportAsync(int x, int y, int width, int height, CancellationToken ct = default)
    {
        var x2 = x + width;
        var y2 = y + height;
        return await db.PixelBlocks
            .Include(b => b.Owner)
            .Where(b => b.Status == PixelBlockStatus.Active &&
                        b.X < x2 && b.X + b.Width > x &&
                        b.Y < y2 && b.Y + b.Height > y)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<bool> HasOverlapAsync(int x, int y, int width, int height, Guid? excludeId = null, CancellationToken ct = default)
    {
        var x2 = x + width;
        var y2 = y + height;
        var query = db.PixelBlocks
            .Where(b => b.Status != PixelBlockStatus.Rejected &&
                        b.Status != PixelBlockStatus.Removed &&
                        b.X < x2 && b.X + b.Width > x &&
                        b.Y < y2 && b.Y + b.Height > y);

        if (excludeId.HasValue)
            query = query.Where(b => b.Id != excludeId.Value);

        return await query.AnyAsync(ct);
    }

    public async Task<IReadOnlyList<PixelBlock>> GetByOwnerAsync(Guid ownerId, CancellationToken ct = default) =>
        await db.PixelBlocks.Include(b => b.Owner).Where(b => b.OwnerId == ownerId)
            .OrderByDescending(b => b.CreatedAt).AsNoTracking().ToListAsync(ct);

    public async Task<IReadOnlyList<PixelBlock>> GetByStatusAsync(PixelBlockStatus status, int page, int pageSize, CancellationToken ct = default) =>
        await db.PixelBlocks.Include(b => b.Owner)
            .Where(b => b.Status == status)
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .AsNoTracking().ToListAsync(ct);

    public async Task<IReadOnlyList<PixelBlock>> SearchAsync(string query, CancellationToken ct = default) =>
        await db.PixelBlocks.Include(b => b.Owner)
            .Where(b => b.Status == PixelBlockStatus.Active &&
                        (b.Title.Contains(query) || (b.Url != null && b.Url.Contains(query))))
            .Take(20).AsNoTracking().ToListAsync(ct);

    public async Task AddAsync(PixelBlock block, CancellationToken ct = default) =>
        await db.PixelBlocks.AddAsync(block, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);

    public Task<int> GetTotalSoldAsync(CancellationToken ct = default) =>
        db.PixelBlocks.CountAsync(b => b.Status == PixelBlockStatus.Active, ct);

    public Task<int> GetTotalPixelsSoldAsync(CancellationToken ct = default) =>
        db.PixelBlocks
            .Where(b => b.Status == PixelBlockStatus.Active)
            .SumAsync(b => b.Width * b.Height, ct);
}
