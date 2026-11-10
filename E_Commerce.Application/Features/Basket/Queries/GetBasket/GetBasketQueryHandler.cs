using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;

namespace E_Commerce.Application.Features.Basket.Queries.GetBasket;

internal sealed class GetBasketQueryHandler(IBasketRepository baskets) : IQueryHandler<GetBasketQuery, BasketDto>
{
    public async Task<Result<BasketDto>> Handle(GetBasketQuery query, CancellationToken ct)
    {
        var basket = await baskets.GetAsync(query.Id, ct);
        return basket is null ? BasketErrors.NotFound(query.Id) : basket.ToDto();
    }
}
