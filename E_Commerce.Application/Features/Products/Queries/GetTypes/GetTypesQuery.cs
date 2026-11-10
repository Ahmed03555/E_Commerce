using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Products.Queries.GetTypes;

/// <summary>Product types / categories (cached for 1 hour).</summary>
public sealed record GetTypesQuery : IQuery<IReadOnlyList<TypeDto>>, ICacheableQuery
{
    string ICacheableQuery.CacheKey => "all";
    string ICacheableQuery.CacheTag => CacheTags.Catalog;
    TimeSpan? ICacheableQuery.CacheDuration => TimeSpan.FromHours(1);
}
