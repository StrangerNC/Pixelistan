using MediatR;
using Pixelistan.Application.Interfaces;
using Pixelistan.Domain.Entities;
using Pixelistan.Infrastructure.Persistence;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace Pixelistan.Api.Modules.Uploads.Commands;

public record UploadImageCommand(IFormFile File, Guid UserId) : IRequest<UploadResult>;
public record UploadResult(Guid UploadId, string Url, int Width, int Height);

public class UploadImageHandler(
    IStorageService storage,
    AppDbContext db,
    IConfiguration config) : IRequestHandler<UploadImageCommand, UploadResult>
{
    private static readonly HashSet<string> AllowedMimeTypes = ["image/jpeg", "image/png", "image/webp"];
    private static readonly byte[][] MagicBytes =
    [
        [0xFF, 0xD8, 0xFF],          // JPEG
        [0x89, 0x50, 0x4E, 0x47],    // PNG
        [0x52, 0x49, 0x46, 0x46],    // WEBP (RIFF)
    ];

    public async Task<UploadResult> Handle(UploadImageCommand req, CancellationToken ct)
    {
        if (req.File.Length > 5 * 1024 * 1024)
            throw new InvalidOperationException("File size exceeds 5MB limit");

        if (!AllowedMimeTypes.Contains(req.File.ContentType))
            throw new InvalidOperationException("Only JPEG, PNG, and WebP images are allowed");

        // Magic bytes validation
        await using var stream = req.File.OpenReadStream();
        var header = new byte[8];
        await stream.ReadAsync(header, ct);
        stream.Seek(0, SeekOrigin.Begin);

        var isValid = MagicBytes.Any(magic =>
            header.Take(magic.Length).SequenceEqual(magic));
        if (!isValid) throw new InvalidOperationException("Invalid file format");

        // Process image with ImageSharp
        using var image = await Image.LoadAsync(stream, ct);

        if (image.Width < 10 || image.Height < 10)
            throw new InvalidOperationException("Image must be at least 10x10 pixels");

        if (image.Width > 2000 || image.Height > 2000)
            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(2000, 2000),
                Mode = ResizeMode.Max
            }));

        var processedStream = new MemoryStream();
        await image.SaveAsync(processedStream, new WebpEncoder { Quality = 85 }, ct);
        processedStream.Seek(0, SeekOrigin.Begin);

        var fileName = $"{Guid.NewGuid():N}.webp";
        var key = await storage.UploadAsync(processedStream, fileName, "image/webp", ct);
        var url = storage.GetPublicUrl(key);

        var upload = new Upload
        {
            UserId = req.UserId,
            OriginalUrl = url,
            ProcessedUrl = url,
            Width = image.Width,
            Height = image.Height,
            FileSize = processedStream.Length
        };
        await db.Uploads.AddAsync(upload, ct);
        await db.SaveChangesAsync(ct);

        return new UploadResult(upload.Id, url, image.Width, image.Height);
    }
}
