using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Marketing;

namespace E_Commerce.Application.Features.Basket.Commands.RemoveBasketCoupon;

internal sealed class RemoveBasketCouponCommandHandler(IBasketRepository baskets)
    : ICommandHandler<RemoveBasketCouponCommand, BasketDto>
{
    public Task<Result<BasketDto>> Handle(RemoveBasketCouponCommand command, CancellationToken ct) =>
        BasketEditor.EditAsync(baskets, command.BasketId, createIfMissing: false, basket =>
        {
            basket.CouponCode = null;
            return Task.FromResult(Result.Ok());
        }, ct);
}
