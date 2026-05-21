using System.Security.Claims;
using Pixelistan.Application.DTOs;
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Api.Modules.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/users").WithTags("Users").RequireAuthorization();

        group.MapGet("/me", async (ClaimsPrincipal user, IUserRepository users, CancellationToken ct) =>
        {
            if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return Results.Unauthorized();
            var u = await users.GetByIdAsync(userId, ct);
            if (u is null) return Results.NotFound();
            return Results.Ok(new UserDto(u.Id, u.Email, u.Username, u.Role.ToString(), u.CreatedAt));
        });

        group.MapGet("/me/pixels", async (ClaimsPrincipal user, IPixelBlockRepository blocks, CancellationToken ct) =>
        {
            if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return Results.Unauthorized();
            var pixelBlocks = await blocks.GetByOwnerAsync(userId, ct);
            var dtos = pixelBlocks.Select(b => new PixelBlockDto(b.Id, b.X, b.Y, b.Width, b.Height,
                b.Title, b.Url, b.ImageUrl, b.Status, b.Owner?.Username ?? "", b.PurchasePrice, b.Views, b.Clicks, b.CreatedAt));
            return Results.Ok(dtos);
        });

        return app;
    }
}
