using System.Security.Claims;
using MediatR;
using Pixelistan.Api.Modules.Pixels.Commands;
using Pixelistan.Api.Modules.Pixels.Queries;

namespace Pixelistan.Api.Modules.Pixels;

public static class PixelEndpoints
{
    public static IEndpointRouteBuilder MapPixelEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/pixels").WithTags("Pixels");

        group.MapGet("", async (int x, int y, int w, int h, IMediator mediator, CancellationToken ct) =>
        {
            if (x < 0 || y < 0 || w <= 0 || h <= 0 || w > 1000 || h > 1000)
                return Results.BadRequest("Invalid viewport parameters");
            return Results.Ok(await mediator.Send(new GetViewportQuery(x, y, w, h), ct));
        });

        group.MapGet("{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            var result = await mediator.Send(new GetPixelBlockQuery(id), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        });

        group.MapPost("/validate", async (ValidatePixelCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct)));

        group.MapPost("/purchase", async (PurchasePixelCommand command, ClaimsPrincipal user, IMediator mediator, CancellationToken ct) =>
        {
            var userId = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await mediator.Send(command with { UserId = userId }, ct);
            return Results.Created($"/api/v1/pixels/{result.Id}", result);
        }).RequireAuthorization().RequireRateLimiting("purchase");

        group.MapGet("/search", async (string q, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new SearchPixelBlocksQuery(q), ct)));

        return app;
    }
}
