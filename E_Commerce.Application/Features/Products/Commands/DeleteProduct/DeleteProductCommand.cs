using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Products.Commands.DeleteProduct;

/// <summary>Admin: soft-delete (old orders still reference the product, so we never hard-delete).</summary>
public sealed record DeleteProductCommand(int Id) : ICommand, ICacheInvalidator
{
    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Products];
}
