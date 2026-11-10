using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Products.Queries.SearchProducts;

/// <summary>
/// Autocomplete endpoint designed for a DEBOUNCED search box on the frontend
/// (≈300 ms): tiny payload, index seek, cached 2 minutes per term.
/// </summary>
public sealed record SearchProductsQuery : IQuery<IReadOnlyList<ProductSuggestionDto>>, ICacheableQuery
{
    [Required, StringLength(100)]
    public string Term { get; init; } = string.Empty;

    [Range(1, 20)]
    public int Limit { get; init; } = 8;

    string ICacheableQuery.CacheKey => $"{Term.Trim().ToLowerInvariant()}:{Limit}";
    string ICacheableQuery.CacheTag => CacheTags.Products;
    TimeSpan? ICacheableQuery.CacheDuration => TimeSpan.FromMinutes(2);
}
