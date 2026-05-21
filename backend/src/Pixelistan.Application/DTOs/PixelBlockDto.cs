using Pixelistan.Domain.Enums;

namespace Pixelistan.Application.DTOs;

public record PixelBlockDto(
    Guid Id,
    int X,
    int Y,
    int Width,
    int Height,
    string Title,
    string? Url,
    string? ImageUrl,
    PixelBlockStatus Status,
    string OwnerUsername,
    decimal PurchasePrice,
    int Views,
    int Clicks,
    DateTimeOffset CreatedAt
);
