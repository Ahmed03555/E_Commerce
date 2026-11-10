using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Basket.Queries.GetBasket;

public sealed record GetBasketQuery(string Id) : IQuery<BasketDto>;
