using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Domain.Entities.Marketing;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace E_Commerce.Application.Features.Basket.Commands.ApplyBasketCoupon;

public sealed record ApplyBasketCouponCommand : ICommand<BasketDto>
{
    [JsonIgnore] public string? BasketId { get; init; } // nullable: comes from the route, not the body
    [Required, StringLength(50)] public string Code { get; init; } = default!;
}
