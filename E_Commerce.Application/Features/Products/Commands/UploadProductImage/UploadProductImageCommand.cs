using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Products.Commands.UploadProductImage;

/// <summary>
/// Admin: upload a product picture. The request returns immediately; the slow
/// WebP conversion / resizing runs later in the background job queue.
/// </summary>
public sealed record UploadProductImageCommand(
    int ProductId,
    Stream Content,
    string FileName,
    long Length) : ICommand<string>, ICacheInvalidator
{
    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Products];
}
