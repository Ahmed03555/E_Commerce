using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Domain.Entities.Baskets;
using E_Commerce.Domain.Entities.Products;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace E_Commerce.Application.Features.Basket.Commands.AddBasketItem;

public sealed record AddBasketItemCommand : ICommand<BasketDto>
{
    [JsonIgnore] public string? BasketId { get; init; } // nullable: comes from the route, not the body
    [Range(1, int.MaxValue)] public int ProductId { get; init; }
    [Range(1, 100)] public int Quantity { get; init; } = 1;
}
