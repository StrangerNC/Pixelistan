using MediatR;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Entities;

namespace Pixelistan.Api.Modules.Pixels.Commands;

public record ValidatePixelCommand(int X, int Y, int Width, int Height) : IRequest<ValidationResult>;
public record ValidationResult(bool IsAvailable, decimal Price, string? ConflictReason = null);

public class ValidatePixelHandler(
    IPixelBlockRepository blocks,
    ICacheService cache,
    IConfiguration config) : IRequestHandler<ValidatePixelCommand, ValidationResult>
{
    public async Task<ValidationResult> Handle(ValidatePixelCommand req, CancellationToken ct)
    {
        var canvasSize = int.TryParse(config["App:CanvasSize"], out var cs) ? cs : 1000;
        var minBlock = int.TryParse(config["App:MinBlockSize"], out var mb) ? mb : 10;
        var maxBlock = int.TryParse(config["App:MaxBlockSize"], out var xb) ? xb : 500;

        if (req.X < 0 || req.Y < 0 || req.X + req.Width > canvasSize || req.Y + req.Height > canvasSize)
            return new ValidationResult(false, 0, "Area is outside canvas bounds");

        if (req.Width < minBlock || req.Height < minBlock)
            return new ValidationResult(false, 0, $"Minimum block size is {minBlock}x{minBlock}");

        if (req.Width % minBlock != 0 || req.Height % minBlock != 0)
            return new ValidationResult(false, 0, $"Dimensions must be multiples of {minBlock}");

        if (req.Width > maxBlock || req.Height > maxBlock)
            return new ValidationResult(false, 0, $"Maximum block size is {maxBlock}x{maxBlock}");

        var hasOverlap = await blocks.HasOverlapAsync(req.X, req.Y, req.Width, req.Height, null, ct);
        if (hasOverlap)
            return new ValidationResult(false, 0, "Area is already taken");

        var price = await CalculatePriceAsync(req.X, req.Y, req.Width, req.Height, ct);
        return new ValidationResult(true, price);
    }

    private async Task<decimal> CalculatePriceAsync(int x, int y, int width, int height, CancellationToken ct)
    {
        var basePrice = decimal.TryParse(config["App:BasePricePerPixel"], out var bp) ? bp : 1m;
        var area = width * height;

        var zones = await cache.GetAsync<List<PricingZone>>("pricing:zones", ct);
        if (zones is null)
            return decimal.Round(basePrice * area, 2, MidpointRounding.AwayFromZero);

        var multiplier = 1.0m;
        var centerX = x + width / 2;
        var centerY = y + height / 2;
        foreach (var zone in zones.OrderByDescending(z => z.PriceMultiplier))
        {
            if (centerX >= zone.X && centerX < zone.X + zone.Width &&
                centerY >= zone.Y && centerY < zone.Y + zone.Height)
            {
                multiplier = zone.PriceMultiplier;
                break;
            }
        }

        return decimal.Round(basePrice * area * multiplier, 2, MidpointRounding.AwayFromZero);
    }
}
