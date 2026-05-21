using Pixelistan.Application.Interfaces;

namespace Pixelistan.Infrastructure.Payments;

public class MockPaymentProvider : IPaymentProvider
{
    public string ProviderName => "mock";

    public Task<PaymentResult> CreatePaymentAsync(PaymentRequest request, CancellationToken ct = default)
    {
        var result = new PaymentResult(
            ProviderId: $"mock_{request.PurchaseId:N}",
            Success: true
        );
        return Task.FromResult(result);
    }

    public Task<bool> VerifyPaymentAsync(string providerPaymentId, CancellationToken ct = default) =>
        Task.FromResult(true);
}
