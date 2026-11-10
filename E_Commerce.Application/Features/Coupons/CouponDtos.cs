using E_Commerce.Domain.Entities.Marketing;

namespace E_Commerce.Application.Features.Coupons;

public sealed record CouponDto(
    int Id,
    string Code,
    DiscountType DiscountType,
    decimal Value,
    decimal MinimumOrderAmount,
    int? MaxUses,
    int UsedCount,
    DateTimeOffset? ExpiresAt,
    bool IsActive);

public sealed record CouponValidationDto(string Code, decimal Discount, decimal SubTotalAfterDiscount);

internal static class CouponProjections
{
    public static readonly System.Linq.Expressions.Expression<Func<Coupon, CouponDto>> ToDto = c => new CouponDto(
        c.Id, c.Code, c.DiscountType, c.Value, c.MinimumOrderAmount, c.MaxUses, c.UsedCount, c.ExpiresAt, c.IsActive);
}
