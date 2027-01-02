using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Products.Commands.DeleteBrand;

public sealed record DeleteBrandCommand(int Id) : ICommand, ICacheInvalidator
{
    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Catalog];
}
