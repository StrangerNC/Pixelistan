using Microsoft.EntityFrameworkCore;
using Pixelistan.Infrastructure.Persistence;

namespace Pixelistan.Api.Modules.Payments;

public static class PaymentEndpoints
{
    public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/payments/{id:guid}/status", async (Guid id, AppDbContext db, CancellationToken ct) =>
        {
            var payment = await db.Payments.FirstOrDefaultAsync(p => p.Id == id, ct);
            if (payment is null) return Results.NotFound();
            return Results.Ok(new { payment.Id, payment.Status, payment.Amount, payment.Provider });
        })
        .WithTags("Payments")
        .RequireAuthorization();

        return app;
    }
}
