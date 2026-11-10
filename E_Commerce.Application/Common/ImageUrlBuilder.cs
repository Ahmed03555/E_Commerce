using Microsoft.Extensions.Options;

namespace E_Commerce.Application.Common;

/// <summary>
/// Turns a stored relative path into a public URL, served from the CDN when configured.
/// The browser then receives AVIF / WebP automatically through content negotiation
/// (see ImageFormatNegotiationMiddleware in the API).
/// </summary>
public interface IImageUrlBuilder
{
    string Build(string? relativePath);
}

internal sealed class ImageUrlBuilder(IOptions<MediaSettings> options) : IImageUrlBuilder
{
    private readonly string _root = BuildRoot(options.Value);

    public string Build(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return string.Empty;

        if (relativePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            relativePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return relativePath; // already absolute (external image)

        return $"{_root}/{relativePath.TrimStart('/')}";
    }

    private static string BuildRoot(MediaSettings settings)
    {
        var host = string.IsNullOrWhiteSpace(settings.CdnBaseUrl) ? settings.BaseUrl : settings.CdnBaseUrl;
        return $"{host.TrimEnd('/')}/{settings.RequestPath.Trim('/')}";
    }
}
