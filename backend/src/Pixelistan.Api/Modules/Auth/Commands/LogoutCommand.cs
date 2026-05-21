using MediatR;
using Pixelistan.Application.Interfaces;
using Pixelistan.Api.Services;

namespace Pixelistan.Api.Modules.Auth.Commands;

public record LogoutCommand(string RefreshToken) : IRequest;

public class LogoutHandler(IUserRepository users, TokenService tokens) : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand request, CancellationToken ct)
    {
        var hash = tokens.HashToken(request.RefreshToken);
        var session = await users.GetSessionByTokenHashAsync(hash, ct);
        if (session is not null)
        {
            await users.RemoveSessionAsync(session, ct);
            await users.SaveChangesAsync(ct);
        }
    }
}
