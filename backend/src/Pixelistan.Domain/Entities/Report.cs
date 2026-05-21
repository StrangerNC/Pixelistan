namespace Pixelistan.Domain.Entities;

public class Report
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ReporterId { get; set; }
    public User Reporter { get; set; } = null!;
    public Guid PixelBlockId { get; set; }
    public PixelBlock PixelBlock { get; set; } = null!;
    public required string Reason { get; set; }
    public string Status { get; set; } = "open";
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
