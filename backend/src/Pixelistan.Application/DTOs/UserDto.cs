namespace Pixelistan.Application.DTOs;

public record UserDto(Guid Id, string Email, string Username, string Role, DateTimeOffset CreatedAt);
