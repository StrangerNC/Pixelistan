using System.Security.Claims;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Enums;
using Pixelistan.Infrastructure.Persistence;

namespace Pixelistan.Api.Modules.Admin;

public record ModerateRequest(string Action);

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var adminGroup = app.MapGroup("/api/v1/admin").WithTags("Admin")
            .RequireAuthorization()
            .RequireAuthorization(policy => policy.RequireRole("Admin"));

        adminGroup.MapGet("/pixels", async (string? status, int page, int pageSize, IPixelBlockRepository blocks, CancellationToken ct) =>
        {
            var blockStatus = status?.ToLowerInvariant() switch
            {
                null or "pending" => PixelBlockStatus.PendingModeration,
                "active" => PixelBlockStatus.Active,
                "rejected" => PixelBlockStatus.Rejected,
                _ => (PixelBlockStatus?)null
            };
            if (blockStatus is null) return Results.BadRequest(new { error = "Invalid status. Valid values: pending, active, rejected" });
            var clampedPageSize = Math.Min(pageSize > 0 ? pageSize : 20, 100);
            var result = await blocks.GetByStatusAsync(blockStatus.Value, page > 0 ? page : 1, clampedPageSize, ct);
            return Results.Ok(result.Select(b => new PixelBlockDto(b.Id, b.X, b.Y, b.Width, b.Height,
                b.Title, b.Url, b.ImageUrl, b.Status, b.Owner?.Username ?? "", b.PurchasePrice, b.Views, b.Clicks, b.CreatedAt)));
        });

        adminGroup.MapPatch("/pixels/{id:guid}/moderate", async (Guid id, ModerateRequest req, AppDbContext db, ICacheService cache, CancellationToken ct) =>
        {
            var block = await db.PixelBlocks.FindAsync([id], ct);
            if (block is null) return Results.NotFound();

            if (string.Equals(req.Action, "approve", StringComparison.OrdinalIgnoreCase))
                block.Status = PixelBlockStatus.Active;
            else if (string.Equals(req.Action, "reject", StringComparison.OrdinalIgnoreCase))
                block.Status = PixelBlockStatus.Rejected;
            else
                return Results.BadRequest(new { error = "Action must be 'approve' or 'reject'" });

            block.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            await cache.RemoveByPatternAsync("canvas:viewport:*", ct);
            return Results.Ok(new { block.Id, block.Status });
        });

        adminGroup.MapPost("/users/{id:guid}/ban", async (Guid id, ClaimsPrincipal caller, AppDbContext db, CancellationToken ct) =>
        {
            if (!Guid.TryParse(caller.FindFirstValue(ClaimTypes.NameIdentifier), out var callerId))
                return Results.Unauthorized();
            if (id == callerId)
                return Results.BadRequest(new { error = "Cannot ban yourself" });

            var user = await db.Users.FindAsync([id], ct);
            if (user is null) return Results.NotFound();
            if (user.Role == UserRole.Admin)
                return Results.BadRequest(new { error = "Cannot ban another admin" });
            if (user.IsBanned) return Results.Conflict(new { error = "User is already banned" });

            user.IsBanned = true;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { user.Id, user.IsBanned });
        });

        adminGroup.MapGet("/stats", async (IPixelBlockRepository blocks, ICacheService cache, CancellationToken ct) =>
        {
            var cacheKey = "canvas:stats";
            var cached = await cache.GetAsync<StatsDto>(cacheKey, ct);
            if (cached is not null) return Results.Ok(cached);

            var totalBlocks = await blocks.GetTotalSoldAsync(ct);
            var totalPixels = await blocks.GetTotalPixelsSoldAsync(ct);
            var stats = new StatsDto(totalBlocks, totalPixels, 0, 0);
            await cache.SetAsync(cacheKey, stats, TimeSpan.FromSeconds(10), ct);
            return Results.Ok(stats);
        });

        return app;
    }
}
