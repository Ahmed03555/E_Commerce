using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Marketing;

namespace E_Commerce.Application.Features.Coupons.Commands.CreateCoupon;

internal sealed class CreateCouponCommandHandler(IUnitOfWork unitOfWork, IReadRepository<Coupon> coupons)
    : ICommandHandler<CreateCouponCommand, CouponDto>
{
    public async Task<Result<CouponDto>> Handle(CreateCouponCommand command, CancellationToken ct)
    {
        var code = command.Code.Trim().ToUpperInvariant();
        if (await coupons.AnyAsync(c => c.Code == code, ct))
            return Error.Conflict("Coupon.DuplicateCode", $"Coupon '{code}' already exists.");

        var coupon = new Coupon
        {
            Code = code,
            DiscountType = command.DiscountType,
            Value = command.Value,
            MinimumOrderAmount = command.MinimumOrderAmount,
            MaxUses = command.MaxUses,
            ExpiresAt = command.ExpiresAt,
        };

        unitOfWork.Repository<Coupon, int>().Add(coupon);
        await unitOfWork.SaveChangesAsync(ct);

        return new CouponDto(coupon.Id, coupon.Code, coupon.DiscountType, coupon.Value, coupon.MinimumOrderAmount,
            coupon.MaxUses, coupon.UsedCount, coupon.ExpiresAt, coupon.IsActive);
    }
}
