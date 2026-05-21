namespace Pixelistan.Application.Interfaces;

public record PaymentRequest(Guid PurchaseId, decimal Amount, string Description);
public record PaymentResult(string ProviderId, bool Success, string? ErrorMessage = null);

public interface IPaymentProvider
{
    string ProviderName { get; }
    Task<PaymentResult> CreatePaymentAsync(PaymentRequest request, CancellationToken ct = default);
    Task<bool> VerifyPaymentAsync(string providerPaymentId, CancellationToken ct = default);
}
