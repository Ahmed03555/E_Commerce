using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Infrastructure.Files;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace E_Commerce.Infrastructure.BackgroundJobs;

/// <summary>
/// Creates "name.webp" next to every jpg/png (resized to max 1200 px, quality 80 → typically
/// 60-80 % smaller). The ImageFormatNegotiation middleware then serves .avif/.webp automatically
/// to browsers that send "Accept: image/avif" / "image/webp".
/// (.avif files are served when present – drop them next to the original, e.g. from a build step.)
/// </summary>
internal sealed class ImageOptimizationJob(IHostEnvironment environment, ILogger<ImageOptimizationJob> logger)
    : IImageOptimizationJob
{
    private const int MaxWidth = 1200;
    private const int Quality = 80;
    private static readonly string[] Convertible = [".jpg", ".jpeg", ".png"];

    private string Root => Path.Combine(environment.ContentRootPath, LocalFileStorage.RootFolder);

    public Task OptimizeAsync(string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(Root, relativePath));
        if (!fullPath.StartsWith(Root, StringComparison.Ordinal) || !File.Exists(fullPath)) return Task.CompletedTask;
        if (!Convertible.Contains(Path.GetExtension(fullPath).ToLowerInvariant())) return Task.CompletedTask;

        var target = Path.ChangeExtension(fullPath, ".webp");
        if (File.Exists(target)) return Task.CompletedTask;

        using var original = SKBitmap.Decode(fullPath);
        if (original is null)
        {
            logger.LogWarning("Could not decode image {Path}", relativePath);
            return Task.CompletedTask;
        }

        SKBitmap? resized = null;
        try
        {
            var source = original;
            if (original.Width > MaxWidth)
            {
                var height = (int)Math.Round(original.Height * (MaxWidth / (double)original.Width));
                resized = original.Resize(new SKImageInfo(MaxWidth, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
                source = resized ?? original;
            }

            using var image = SKImage.FromBitmap(source);
            using var data = image.Encode(SKEncodedImageFormat.Webp, Quality);
            using var output = File.Create(target);
            data.SaveTo(output);

            logger.LogInformation("Optimized {Path}: {Before} KB → {After} KB",
                relativePath, new FileInfo(fullPath).Length / 1024, data.Size / 1024);
        }
        finally
        {
            resized?.Dispose();
        }

        return Task.CompletedTask;
    }

    public async Task OptimizeAllAsync()
    {
        if (!Directory.Exists(Root)) return;

        var files = Directory.EnumerateFiles(Root, "*.*", SearchOption.AllDirectories)
            .Where(f => Convertible.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .Where(f => !File.Exists(Path.ChangeExtension(f, ".webp")));

        foreach (var file in files)
            await OptimizeAsync(Path.GetRelativePath(Root, file));
    }
}
