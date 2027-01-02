using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Products.Queries.GetProducts;

/// <summary>Paginated, filtered, sorted product list (cached in Redis for 60 s).</summary>
public sealed record GetProductsQuery : PagedQuery, IQuery<PaginatedResult<ProductDto>>, ICacheableQuery
{
    public int? BrandId { get; init; }
    public int? TypeId { get; init; }
    [StringLength(100)] public string? Search { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public ProductSortOption Sort { get; init; } = ProductSortOption.Newest;

    string ICacheableQuery.CacheKey =>
        $"b{BrandId}:t{TypeId}:q{Search?.Trim().ToLowerInvariant()}:min{MinPrice}:max{MaxPrice}:s{Sort}:p{PageIndex}:{PageSize}";

    string ICacheableQuery.CacheTag => CacheTags.Products;
    TimeSpan? ICacheableQuery.CacheDuration => TimeSpan.FromSeconds(60);
}
