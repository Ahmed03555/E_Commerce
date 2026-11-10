using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Coupons.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Marketing;

namespace E_Commerce.Application.Features.Coupons.Queries.ValidateCoupon;

internal sealed class ValidateCouponQueryHandler(IReadRepository<Coupon> coupons, TimeProvider clock)
    : IQueryHandler<ValidateCouponQuery, CouponValidationDto>
{
    public async Task<Result<CouponValidationDto>> Handle(ValidateCouponQuery query, CancellationToken ct)
    {
        var code = query.Code.Trim().ToUpperInvariant();
        var coupon = await coupons.FirstOrDefaultAsync(new CouponByCodeSpecification(code), c => c, ct);
        if (coupon is null) return Error.NotFound("Coupon.NotFound", $"Coupon '{code}' does not exist.");

        var discount = coupon.CalculateDiscount(query.SubTotal, clock.GetUtcNow());
        if (discount.IsFailure) return Result<CouponValidationDto>.Fail(discount.Errors);

        return new CouponValidationDto(code, discount.Value, query.SubTotal - discount.Value);
    }
}
