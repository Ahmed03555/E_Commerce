using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Domain.Entities.Baskets;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Basket.Commands.RemoveBasketItem;

public sealed record RemoveBasketItemCommand(string BasketId, int ProductId) : ICommand<BasketDto>;
