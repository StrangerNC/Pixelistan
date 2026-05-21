using Pixelistan.Domain.Enums;

namespace Pixelistan.Domain.Entities;

public class Payment
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid PurchaseId { get; set; }
    public Purchase Purchase { get; set; } = null!;
    public required string Provider { get; set; }
    public string? ProviderPaymentId { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
