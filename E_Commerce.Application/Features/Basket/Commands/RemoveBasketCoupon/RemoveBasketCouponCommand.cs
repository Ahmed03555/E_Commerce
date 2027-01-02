using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Domain.Entities.Marketing;

namespace E_Commerce.Application.Features.Basket.Commands.RemoveBasketCoupon;

public sealed record RemoveBasketCouponCommand(string BasketId) : ICommand<BasketDto>;
