using MediatR;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Api.Modules.Pixels.Queries;

public record GetPixelBlockQuery(Guid Id) : IRequest<PixelBlockDto?>;

public class GetPixelBlockHandler(IPixelBlockRepository blocks)
    : IRequestHandler<GetPixelBlockQuery, PixelBlockDto?>
{
    public async Task<PixelBlockDto?> Handle(GetPixelBlockQuery req, CancellationToken ct)
    {
        var block = await blocks.GetByIdAsync(req.Id, ct);
        if (block is null) return null;

        block.Views++;
        await blocks.SaveChangesAsync(ct);

        return new PixelBlockDto(block.Id, block.X, block.Y, block.Width, block.Height,
            block.Title, block.Url, block.ImageUrl, block.Status, block.Owner.Username,
            block.PurchasePrice, block.Views, block.Clicks, block.CreatedAt);
    }
}
