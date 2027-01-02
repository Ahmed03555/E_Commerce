using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Products;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Entities.Products;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace E_Commerce.Application.Features.Products.Queries.GetRelatedProducts;

public sealed record GetRelatedProductsQuery : IQuery<IReadOnlyList<ProductDto>>, ICacheableQuery
{
    [JsonIgnore] public int ProductId { get; init; }
    [Range(1, 20)] public int Take { get; init; } = 8;

    string ICacheableQuery.CacheKey => $"related:{ProductId}:{Take}";
    string ICacheableQuery.CacheTag => CacheTags.Products;
    TimeSpan? ICacheableQuery.CacheDuration => TimeSpan.FromMinutes(5);
}
