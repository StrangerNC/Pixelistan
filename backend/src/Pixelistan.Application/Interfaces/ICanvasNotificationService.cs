using Pixelistan.Application.DTOs;

namespace Pixelistan.Application.Interfaces;

public interface ICanvasNotificationService
{
    Task BroadcastBlockPurchasedAsync(PixelBlockDto block, CancellationToken ct = default);
    Task BroadcastStatsUpdatedAsync(StatsDto stats, CancellationToken ct = default);
}
