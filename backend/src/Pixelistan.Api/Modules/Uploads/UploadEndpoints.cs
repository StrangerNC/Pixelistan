using System.Security.Claims;
using MediatR;
using Pixelistan.Api.Modules.Uploads.Commands;

namespace Pixelistan.Api.Modules.Uploads;

public static class UploadEndpoints
{
    public static IEndpointRouteBuilder MapUploadEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/uploads", async (IFormFile file, ClaimsPrincipal user, IMediator mediator, CancellationToken ct) =>
        {
            var userId = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await mediator.Send(new UploadImageCommand(file, userId), ct);
            return Results.Ok(result);
        })
        .WithTags("Uploads")
        .RequireAuthorization()
        .RequireRateLimiting("upload")
        .DisableAntiforgery();

        return app;
    }
}
