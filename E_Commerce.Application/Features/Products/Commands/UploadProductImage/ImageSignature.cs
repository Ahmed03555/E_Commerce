namespace E_Commerce.Application.Features.Products.Commands.UploadProductImage;

/// <summary>Checks the file's magic bytes match its extension (a renamed .html is not a .jpg).</summary>
internal static class ImageSignature
{
    public static async Task<bool> MatchesAsync(Stream content, string extension, CancellationToken ct)
    {
        var header = new byte[12];
        var start = content.Position;
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        content.Position = start;

        return read == header.Length && Matches(header, extension.ToLowerInvariant());
    }

    private static bool Matches(ReadOnlySpan<byte> h, string extension) => extension switch
    {
        ".jpg" or ".jpeg" => h[..3].SequenceEqual<byte>([0xFF, 0xD8, 0xFF]),
        ".png" => h[..8].SequenceEqual<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
        ".webp" => h[..4].SequenceEqual("RIFF"u8) && h.Slice(8, 4).SequenceEqual("WEBP"u8),
        ".avif" => h.Slice(4, 4).SequenceEqual("ftyp"u8) &&
                   (h.Slice(8, 4).SequenceEqual("avif"u8) || h.Slice(8, 4).SequenceEqual("avis"u8)),
        _ => false,
    };
}
