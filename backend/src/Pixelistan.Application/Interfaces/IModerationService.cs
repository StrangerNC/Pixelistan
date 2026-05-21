namespace Pixelistan.Application.Interfaces;

public enum ModerationResult { Approved, Rejected, RequiresManualReview }

public interface IModerationService
{
    Task<ModerationResult> CheckImageAsync(string imageUrl, CancellationToken ct = default);
}
