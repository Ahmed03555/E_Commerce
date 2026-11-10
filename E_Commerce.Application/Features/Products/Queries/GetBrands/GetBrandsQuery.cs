using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Products.Queries.GetBrands;

/// <summary>Brands rarely change → cached for 1 hour (invalidated when a brand is added).</summary>
public sealed record GetBrandsQuery : IQuery<IReadOnlyList<BrandDto>>, ICacheableQuery
{
    string ICacheableQuery.CacheKey => "all";
    string ICacheableQuery.CacheTag => CacheTags.Catalog;
    TimeSpan? ICacheableQuery.CacheDuration => TimeSpan.FromHours(1);
}
