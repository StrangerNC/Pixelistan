using Pixelistan.Application.Interfaces;

namespace Pixelistan.Infrastructure.Moderation;

public class MockModerationService : IModerationService
{
    public Task<ModerationResult> CheckImageAsync(string imageUrl, CancellationToken ct = default) =>
        Task.FromResult(ModerationResult.Approved);
}
