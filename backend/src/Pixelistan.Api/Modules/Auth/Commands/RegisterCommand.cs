using MediatR;
using Microsoft.EntityFrameworkCore;
using Pixelistan.Api.Exceptions;
using Pixelistan.Application.Interfaces;
using Pixelistan.Api.Services;
using Pixelistan.Domain.Entities;

namespace Pixelistan.Api.Modules.Auth.Commands;

public record RegisterCommand(string Email, string Username, string Password) : IRequest<AuthResult>;
public record AuthResult(string AccessToken, string RefreshToken, UserInfo User);
public record UserInfo(Guid Id, string Email, string Username, string Role);

public class RegisterHandler(IUserRepository users, TokenService tokens) : IRequestHandler<RegisterCommand, AuthResult>
{
    public async Task<AuthResult> Handle(RegisterCommand request, CancellationToken ct)
    {
        if (await users.EmailExistsAsync(request.Email, ct))
            throw new ConflictException("Email already registered");
        if (await users.UsernameExistsAsync(request.Username, ct))
            throw new ConflictException("Username already taken");

        var user = new User
        {
            Email = request.Email.ToLowerInvariant(),
            Username = request.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };
        await users.AddAsync(user, ct);

        var refreshToken = tokens.GenerateRefreshToken();
        var session = new Session
        {
            UserId = user.Id,
            RefreshTokenHash = tokens.HashToken(refreshToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
        };
        await users.AddSessionAsync(session, ct);
        try
        {
            await users.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("Email or username already registered");
        }

        return new AuthResult(
            tokens.GenerateAccessToken(user),
            refreshToken,
            new UserInfo(user.Id, user.Email, user.Username, user.Role.ToString())
        );
    }
}
