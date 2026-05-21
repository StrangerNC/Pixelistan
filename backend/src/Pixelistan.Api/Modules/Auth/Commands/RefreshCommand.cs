using MediatR;
using Pixelistan.Application.Interfaces;
using Pixelistan.Api.Services;
using Pixelistan.Domain.Entities;

namespace Pixelistan.Api.Modules.Auth.Commands;

public record RefreshCommand(string RefreshToken) : IRequest<AuthResult>;

public class RefreshHandler(IUserRepository users, TokenService tokens) : IRequestHandler<RefreshCommand, AuthResult>
{
    public async Task<AuthResult> Handle(RefreshCommand request, CancellationToken ct)
    {
        var hash = tokens.HashToken(request.RefreshToken);
        var session = await users.GetSessionByTokenHashAsync(hash, ct)
            ?? throw new UnauthorizedAccessException("Invalid or expired refresh token");

        var user = session.User;
        if (user.IsBanned) throw new UnauthorizedAccessException("Account is banned");

        await users.RemoveSessionAsync(session, ct);

        var newRefreshToken = tokens.GenerateRefreshToken();
        var newSession = new Session
        {
            UserId = user.Id,
            RefreshTokenHash = tokens.HashToken(newRefreshToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
        };
        await users.AddSessionAsync(newSession, ct);
        await users.SaveChangesAsync(ct);

        return new AuthResult(
            tokens.GenerateAccessToken(user),
            newRefreshToken,
            new UserInfo(user.Id, user.Email, user.Username, user.Role.ToString())
        );
    }
}
