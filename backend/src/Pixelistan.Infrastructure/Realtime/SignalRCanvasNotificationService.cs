using Microsoft.AspNetCore.SignalR;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Infrastructure.Realtime;

public class SignalRCanvasNotificationService<THub>(IHubContext<THub> hub) : ICanvasNotificationService
    where THub : Hub
{
    public Task BroadcastBlockPurchasedAsync(PixelBlockDto block, CancellationToken ct = default) =>
        hub.Clients.Group("global").SendAsync("BlockPurchased", block, ct);

    public Task BroadcastStatsUpdatedAsync(StatsDto stats, CancellationToken ct = default) =>
        hub.Clients.Group("global").SendAsync("StatsUpdated", stats, ct);
}
