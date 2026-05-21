using MediatR;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Entities;
using Pixelistan.Domain.Enums;
using Pixelistan.Infrastructure.Persistence;
using Pixelistan.Api.Exceptions;

namespace Pixelistan.Api.Modules.Pixels.Commands;

public record PurchasePixelCommand(
    int X, int Y, int Width, int Height,
    string Title, string? Url, Guid UploadId,
    Guid UserId) : IRequest<PixelBlockDto>;

public class PurchasePixelHandler(
    IPixelBlockRepository blocks,
    IUserRepository users,
    IPaymentProvider payment,
    IModerationService moderation,
    ICanvasNotificationService notifications,
    ICacheService cache,
    AppDbContext db,
    IConfiguration config) : IRequestHandler<PurchasePixelCommand, PixelBlockDto>
{
    public async Task<PixelBlockDto> Handle(PurchasePixelCommand req, CancellationToken ct)
    {
        var hasOverlap = await blocks.HasOverlapAsync(req.X, req.Y, req.Width, req.Height, null, ct);
        if (hasOverlap) throw new ConflictException("Area is already taken");

        var basePrice = decimal.TryParse(config["App:BasePricePerPixel"], out var bp) ? bp : 1m;
        var price = await CalculatePriceAsync(req.X, req.Y, req.Width, req.Height, basePrice, ct);

        var upload = await db.Uploads.FindAsync([req.UploadId], ct)
            ?? throw new InvalidOperationException("Upload not found");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var block = new PixelBlock
            {
                OwnerId = req.UserId,
                X = req.X, Y = req.Y, Width = req.Width, Height = req.Height,
                Title = req.Title,
                Url = req.Url,
                ImageUrl = upload.ProcessedUrl ?? upload.OriginalUrl,
                Status = PixelBlockStatus.PendingModeration,
                PurchasePrice = price
            };
            await blocks.AddAsync(block, ct);
            await blocks.SaveChangesAsync(ct);

            var purchase = new Purchase
            {
                UserId = req.UserId,
                PixelBlockId = block.Id,
                Amount = price,
                Status = PurchaseStatus.Pending
            };
            await db.Purchases.AddAsync(purchase, ct);
            await db.SaveChangesAsync(ct);

            var paymentResult = await payment.CreatePaymentAsync(
                new PaymentRequest(purchase.Id, price, $"Pixels {req.Width}x{req.Height}"), ct);

            var paymentRecord = new Payment
            {
                PurchaseId = purchase.Id,
                Provider = payment.ProviderName,
                ProviderPaymentId = paymentResult.ProviderId,
                Status = paymentResult.Success ? PaymentStatus.Completed : PaymentStatus.Failed,
                Amount = price
            };
            await db.Payments.AddAsync(paymentRecord, ct);

            purchase.Status = paymentResult.Success ? PurchaseStatus.Completed : PurchaseStatus.Failed;
            await db.SaveChangesAsync(ct);

            await tx.CommitAsync(ct);

            _ = Task.Run(async () =>
            {
                var moderationResult = await moderation.CheckImageAsync(block.ImageUrl!, CancellationToken.None);
                block.Status = moderationResult == ModerationResult.Approved
                    ? PixelBlockStatus.Active
                    : PixelBlockStatus.Rejected;
                upload.ModerationStatus = moderationResult == ModerationResult.Approved
                    ? ModerationStatus.Approved
                    : ModerationStatus.Rejected;
                await blocks.SaveChangesAsync(CancellationToken.None);

                if (block.Status == PixelBlockStatus.Active)
                {
                    var owner = await users.GetByIdAsync(req.UserId);
                    var dto = MapToDto(block, owner!.Username);
                    await notifications.BroadcastBlockPurchasedAsync(dto);
                    await cache.RemoveByPatternAsync("canvas:viewport:*");
                }
            });

            var user = await users.GetByIdAsync(req.UserId, ct);
            return MapToDto(block, user!.Username);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    private async Task<decimal> CalculatePriceAsync(int x, int y, int width, int height, decimal basePrice, CancellationToken ct)
    {
        var area = width * height;
        var zones = await cache.GetAsync<List<PricingZone>>("pricing:zones", ct);
        if (zones is null) return basePrice * area;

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
        return basePrice * area * multiplier;
    }

    private static PixelBlockDto MapToDto(PixelBlock b, string username) =>
        new(b.Id, b.X, b.Y, b.Width, b.Height, b.Title, b.Url,
            b.ImageUrl, b.Status, username, b.PurchasePrice, b.Views, b.Clicks, b.CreatedAt);
}
