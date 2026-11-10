using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Products.Queries.GetProductById;

public sealed record GetProductByIdQuery(int Id) : IQuery<ProductDto>, ICacheableQuery
{
    string ICacheableQuery.CacheKey => Id.ToString();
    string ICacheableQuery.CacheTag => CacheTags.Products;
    TimeSpan? ICacheableQuery.CacheDuration => TimeSpan.FromMinutes(5);
}
