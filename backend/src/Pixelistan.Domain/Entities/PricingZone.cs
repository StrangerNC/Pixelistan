namespace Pixelistan.Domain.Entities;

public class PricingZone
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Name { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public decimal PriceMultiplier { get; set; } = 1.0m;
}
