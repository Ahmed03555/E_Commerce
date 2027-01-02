using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Application.Features.Coupons.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Marketing;

namespace E_Commerce.Application.Features.Basket.Commands.ApplyBasketCoupon;

internal sealed class ApplyBasketCouponCommandHandler(
    IBasketRepository baskets, IReadRepository<Coupon> coupons, TimeProvider clock)
    : ICommandHandler<ApplyBasketCouponCommand, BasketDto>
{
    public Task<Result<BasketDto>> Handle(ApplyBasketCouponCommand command, CancellationToken ct) =>
        BasketEditor.EditAsync(baskets, command.BasketId!, createIfMissing: false, async basket =>
        {
            var code = command.Code.Trim().ToUpperInvariant();
            var coupon = await coupons.FirstOrDefaultAsync(new CouponByCodeSpecification(code), c => c, ct);
            if (coupon is null) return Error.NotFound("Coupon.NotFound", $"Coupon '{code}' does not exist.");

            var discount = coupon.CalculateDiscount(basket.Items.Sum(i => i.Price * i.Quantity), clock.GetUtcNow());
            if (discount.IsFailure) return Result.Fail(discount.Errors);

            basket.CouponCode = code;
            return Result.Ok();
        }, ct);
}
