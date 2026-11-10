using E_Commerce.Application.Abstractions.Services;
using Microsoft.Extensions.Hosting;

namespace E_Commerce.Infrastructure.Files;

/// <summary>
/// Saves uploads under {ContentRoot}/Files. In Docker this folder is a SHARED volume,
/// so every app instance behind the load balancer serves the same images.
/// Swap this class for S3 / Azure Blob without touching any handler.
/// </summary>
internal sealed class LocalFileStorage(IHostEnvironment environment) : IFileStorage
{
    public const string RootFolder = "Files";

    public string RootPath => Path.Combine(environment.ContentRootPath, RootFolder);

    public async Task<string> SaveAsync(Stream content, string fileName, string folder, CancellationToken ct = default)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var safeFolder = folder.Replace('\\', '/').Trim('/');
        var directory = Path.Combine(RootPath, safeFolder);
        Directory.CreateDirectory(directory);

        // Random name: no path traversal, no collisions, safe for long-term CDN caching.
        var name = $"{Guid.CreateVersion7():N}{extension}";
        await using (var file = new FileStream(Path.Combine(directory, name), FileMode.CreateNew, FileAccess.Write,
                         FileShare.None, bufferSize: 81920, useAsync: true))
        {
            await content.CopyToAsync(file, ct);
        }

        return $"{safeFolder}/{name}";
    }

    public Task DeleteAsync(string relativePath, CancellationToken ct = default)
    {
        var fullPath = Path.GetFullPath(Path.Combine(RootPath, relativePath));
        if (fullPath.StartsWith(RootPath, StringComparison.Ordinal) && File.Exists(fullPath))
            File.Delete(fullPath);
        return Task.CompletedTask;
    }
}
