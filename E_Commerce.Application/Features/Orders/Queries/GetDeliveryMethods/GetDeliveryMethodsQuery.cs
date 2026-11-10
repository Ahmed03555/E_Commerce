using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Orders.Queries.GetDeliveryMethods;

public sealed record GetDeliveryMethodsQuery : IQuery<IReadOnlyList<DeliveryMethodDto>>, ICacheableQuery
{
    string ICacheableQuery.CacheKey => "all";
    string ICacheableQuery.CacheTag => CacheTags.Catalog;
    TimeSpan? ICacheableQuery.CacheDuration => TimeSpan.FromHours(1);
}
