using Pixelistan.Domain.Enums;

namespace Pixelistan.Domain.Entities;

public class PixelBlock
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid OwnerId { get; set; }
    public User Owner { get; set; } = null!;

    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }

    public required string Title { get; set; }
    public string? Url { get; set; }
    public string? ImageUrl { get; set; }

    public PixelBlockStatus Status { get; set; } = PixelBlockStatus.PendingModeration;
    public decimal PurchasePrice { get; set; }
    public int Views { get; set; }
    public int Clicks { get; set; }

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public bool Overlaps(int x, int y, int width, int height) =>
        !(x + width <= X || x >= X + Width || y + height <= Y || y >= Y + Height);
}
