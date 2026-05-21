using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Pixelistan.Application.Interfaces;

namespace Pixelistan.Infrastructure.Storage;

public class LocalStorageService(IConfiguration config, IWebHostEnvironment env) : IStorageService
{
    private readonly string _basePath = Path.Combine(env.ContentRootPath, "uploads");
    private readonly string _baseUrl = config["Storage:LocalBaseUrl"] ?? "http://localhost:8080/uploads";

    public async Task<string> UploadAsync(Stream content, string fileName, string contentType, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_basePath);
        var safeName = Path.GetFileName(fileName);
        var key = $"{Guid.NewGuid():N}_{safeName}";
        var filePath = Path.Combine(_basePath, key);
        await using var fs = File.Create(filePath);
        await content.CopyToAsync(fs, ct);
        return key;
    }

    public Task DeleteAsync(string key, CancellationToken ct = default)
    {
        var filePath = Path.Combine(_basePath, key);
        if (File.Exists(filePath)) File.Delete(filePath);
        return Task.CompletedTask;
    }

    public string GetPublicUrl(string key) => $"{_baseUrl}/{key}";
}
