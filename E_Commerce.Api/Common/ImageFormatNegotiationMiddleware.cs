using Microsoft.Extensions.Caching.Memory;
using Microsoft.Net.Http.Headers;

namespace E_Commerce.Api.Common;

/// <summary>
/// Serves the smallest image format the browser supports, from the SAME url:
/// GET /Files/Images/Products/shirt.jpg
///   • Accept contains image/avif and shirt.avif exists → serves shirt.avif
///   • else Accept contains image/webp and shirt.webp exists → serves shirt.webp
///   • else the original jpg.
/// "Vary: Accept" keeps CDNs / browser caches correct.
/// </summary>
internal sealed class ImageFormatNegotiationMiddleware(RequestDelegate next, IWebHostEnvironment environment, IMemoryCache cache)
{
    private static readonly string[] Negotiable = [".jpg", ".jpeg", ".png"];
    private readonly string _root = Path.Combine(environment.ContentRootPath, "Files");

    public Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value;
        if (path is null || !path.StartsWith("/Files/", StringComparison.OrdinalIgnoreCase) ||
            !Negotiable.Contains(Path.GetExtension(path).ToLowerInvariant()))
            return next(context);

        context.Response.Headers.Append(HeaderNames.Vary, HeaderNames.Accept);

        var accept = context.Request.Headers.Accept.ToString();
        var relative = path["/Files/".Length..];

        if (accept.Contains("image/avif", StringComparison.OrdinalIgnoreCase) && Exists(relative, ".avif"))
            context.Request.Path = Path.ChangeExtension(path, ".avif");
        else if (accept.Contains("image/webp", StringComparison.OrdinalIgnoreCase) && Exists(relative, ".webp"))
            context.Request.Path = Path.ChangeExtension(path, ".webp");

        return next(context);
    }

    // File.Exists result cached for 5 minutes → no disk hit on every image request.
    private bool Exists(string relative, string extension) =>
        cache.GetOrCreate($"img-exists:{relative}{extension}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            entry.Size = 1;
            var full = Path.GetFullPath(Path.Combine(_root, Path.ChangeExtension(relative, extension)));
            return full.StartsWith(_root, StringComparison.Ordinal) && File.Exists(full);
        });
}
