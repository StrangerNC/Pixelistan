using Pixelistan.Domain.Enums;

namespace Pixelistan.Domain.Entities;

public class Purchase
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid PixelBlockId { get; set; }
    public PixelBlock PixelBlock { get; set; } = null!;
    public decimal Amount { get; set; }
    public PurchaseStatus Status { get; set; } = PurchaseStatus.Pending;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public Payment? Payment { get; set; }
}
