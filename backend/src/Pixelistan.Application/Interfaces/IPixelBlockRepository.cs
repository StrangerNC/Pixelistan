using Pixelistan.Domain.Entities;
using Pixelistan.Domain.Enums;

namespace Pixelistan.Application.Interfaces;

public interface IPixelBlockRepository
{
    Task<PixelBlock?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<PixelBlock>> GetByViewportAsync(int x, int y, int width, int height, CancellationToken ct = default);
    Task<bool> HasOverlapAsync(int x, int y, int width, int height, Guid? excludeId = null, CancellationToken ct = default);
    Task<IReadOnlyList<PixelBlock>> GetByOwnerAsync(Guid ownerId, CancellationToken ct = default);
    Task<IReadOnlyList<PixelBlock>> GetByStatusAsync(PixelBlockStatus status, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<PixelBlock>> SearchAsync(string query, CancellationToken ct = default);
    Task AddAsync(PixelBlock block, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
    Task<int> GetTotalSoldAsync(CancellationToken ct = default);
    Task<int> GetTotalPixelsSoldAsync(CancellationToken ct = default);
}
