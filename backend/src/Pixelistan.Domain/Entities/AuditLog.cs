namespace Pixelistan.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid? ActorId { get; set; }
    public required string Action { get; set; }
    public required string EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string? Metadata { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
