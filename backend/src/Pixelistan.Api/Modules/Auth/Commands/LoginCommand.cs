using MediatR;
using Pixelistan.Application.Interfaces;
using Pixelistan.Api.Services;
using Pixelistan.Domain.Entities;

namespace Pixelistan.Api.Modules.Auth.Commands;

public record LoginCommand(string Email, string Password) : IRequest<AuthResult>;

public class LoginHandler(IUserRepository users, TokenService tokens) : IRequestHandler<LoginCommand, AuthResult>
{
    public async Task<AuthResult> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(request.Email, ct)
            ?? throw new UnauthorizedAccessException("Invalid credentials");

        if (user.IsBanned)
            throw new UnauthorizedAccessException("Account is banned");

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials");

        var refreshToken = tokens.GenerateRefreshToken();
        var session = new Session
        {
            UserId = user.Id,
            RefreshTokenHash = tokens.HashToken(refreshToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
        };
        await users.AddSessionAsync(session, ct);
        await users.SaveChangesAsync(ct);

        return new AuthResult(
            tokens.GenerateAccessToken(user),
            refreshToken,
            new UserInfo(user.Id, user.Email, user.Username, user.Role.ToString())
        );
    }
}
