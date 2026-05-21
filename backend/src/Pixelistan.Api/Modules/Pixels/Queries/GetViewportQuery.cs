using MediatR;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Api.Modules.Pixels.Queries;

public record GetViewportQuery(int X, int Y, int Width, int Height) : IRequest<IReadOnlyList<PixelBlockDto>>;

public class GetViewportHandler(IPixelBlockRepository blocks, ICacheService cache)
    : IRequestHandler<GetViewportQuery, IReadOnlyList<PixelBlockDto>>
{
    public async Task<IReadOnlyList<PixelBlockDto>> Handle(GetViewportQuery req, CancellationToken ct)
    {
        var cacheKey = $"canvas:viewport:{req.X}:{req.Y}:{req.Width}:{req.Height}";
        var cached = await cache.GetAsync<IReadOnlyList<PixelBlockDto>>(cacheKey, ct);
        if (cached is not null) return cached;

        var blockList = await blocks.GetByViewportAsync(req.X, req.Y, req.Width, req.Height, ct);
        var dtos = blockList.Select(b => new PixelBlockDto(
            b.Id, b.X, b.Y, b.Width, b.Height, b.Title, b.Url,
            b.ImageUrl, b.Status, b.Owner.Username, b.PurchasePrice, b.Views, b.Clicks, b.CreatedAt
        )).ToList();

        await cache.SetAsync(cacheKey, dtos, TimeSpan.FromSeconds(30), ct);
        return dtos;
    }
}
