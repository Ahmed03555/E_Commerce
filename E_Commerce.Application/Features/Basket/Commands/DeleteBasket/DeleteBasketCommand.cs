using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Basket.Commands.DeleteBasket;

public sealed record DeleteBasketCommand(string Id) : ICommand;
