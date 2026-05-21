using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Pixelistan.Infrastructure.Persistence;

namespace Pixelistan.Api.Modules.Payments;

public static class PaymentEndpoints
{
    public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/payments/{id:guid}/status", async (Guid id, ClaimsPrincipal caller, AppDbContext db, CancellationToken ct) =>
        {
            if (!Guid.TryParse(caller.FindFirstValue(ClaimTypes.NameIdentifier), out var callerId))
                return Results.Unauthorized();

            var payment = await db.Payments
                .Include(p => p.Purchase)
                .FirstOrDefaultAsync(p => p.Id == id, ct);
            if (payment is null) return Results.NotFound();

            var isAdmin = caller.IsInRole("Admin");
            if (!isAdmin && payment.Purchase.UserId != callerId)
                return Results.Forbid();

            return Results.Ok(new { payment.Id, payment.Status, payment.Amount, payment.Provider });
        })
        .WithTags("Payments")
        .RequireAuthorization();

        return app;
    }
}
