using MediatR;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Api.Modules.Pixels.Queries;

public record SearchPixelBlocksQuery(string Q) : IRequest<IReadOnlyList<PixelBlockDto>>;

public class SearchPixelBlocksHandler(IPixelBlockRepository blocks)
    : IRequestHandler<SearchPixelBlocksQuery, IReadOnlyList<PixelBlockDto>>
{
    public async Task<IReadOnlyList<PixelBlockDto>> Handle(SearchPixelBlocksQuery req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Q) || req.Q.Length < 2)
            return [];
        var results = await blocks.SearchAsync(req.Q, ct);
        return results.Select(b => new PixelBlockDto(b.Id, b.X, b.Y, b.Width, b.Height,
            b.Title, b.Url, b.ImageUrl, b.Status, b.Owner.Username,
            b.PurchasePrice, b.Views, b.Clicks, b.CreatedAt)).ToList();
    }
}
