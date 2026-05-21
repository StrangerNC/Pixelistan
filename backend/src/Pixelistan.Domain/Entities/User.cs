using Pixelistan.Domain.Enums;

namespace Pixelistan.Domain.Entities;

public class User
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Email { get; set; }
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public UserRole Role { get; set; } = UserRole.User;
    public bool IsBanned { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    public ICollection<PixelBlock> PixelBlocks { get; init; } = [];
    public ICollection<Session> Sessions { get; init; } = [];
}
