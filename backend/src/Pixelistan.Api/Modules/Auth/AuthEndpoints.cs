using MediatR;
using Pixelistan.Api.Modules.Auth.Commands;

namespace Pixelistan.Api.Modules.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth").WithTags("Auth");

        group.MapPost("/register", async (RegisterCommand command, IMediator mediator, CancellationToken ct) =>
        {
            var result = await mediator.Send(command, ct);
            return Results.Created("/api/v1/auth/me", result);
        }).RequireRateLimiting("auth");

        group.MapPost("/login", async (LoginCommand command, IMediator mediator, CancellationToken ct) =>
        {
            var result = await mediator.Send(command, ct);
            return Results.Ok(result);
        }).RequireRateLimiting("auth");

        group.MapPost("/refresh", async (RefreshCommand command, IMediator mediator, CancellationToken ct) =>
        {
            var result = await mediator.Send(command, ct);
            return Results.Ok(result);
        });

        group.MapPost("/logout", async (LogoutCommand command, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(command, ct);
            return Results.NoContent();
        }).RequireAuthorization();

        return app;
    }
}
