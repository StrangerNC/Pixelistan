using MediatR;
using Pixelistan.Api.Exceptions;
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
    AppDbContext db) : IRequestHandler<UploadImageCommand, UploadResult>
{
    private static readonly HashSet<string> AllowedMimeTypes = ["image/jpeg", "image/png", "image/webp"];

    public async Task<UploadResult> Handle(UploadImageCommand req, CancellationToken ct)
    {
        if (req.File.Length > 5 * 1024 * 1024)
            throw new BadRequestException("File size exceeds 5MB limit");

        if (!AllowedMimeTypes.Contains(req.File.ContentType))
            throw new BadRequestException("Only JPEG, PNG, and WebP images are allowed");

        // Magic bytes validation
        await using var stream = req.File.OpenReadStream();
        var header = new byte[12];
        await stream.ReadExactlyAsync(header, ct);
        stream.Seek(0, SeekOrigin.Begin);

        var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        var isWebp = header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                  && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
        var isValid = isJpeg || isPng || isWebp;
        if (!isValid) throw new BadRequestException("Invalid file format");

        // Process image with ImageSharp
        using var image = await Image.LoadAsync(stream, ct);

        if (image.Width < 10 || image.Height < 10)
            throw new BadRequestException("Image must be at least 10x10 pixels");

        if (image.Width > 2000 || image.Height > 2000)
            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(2000, 2000),
                Mode = ResizeMode.Max
            }));

        using var processedStream = new MemoryStream();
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
