using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Basket.Commands.UpsertBasket;

/// <summary>Create or replace the basket (stored in Redis for 7 days).</summary>
public sealed record UpsertBasketCommand([property: Required] BasketDto Basket) : ICommand<BasketDto>;
