using E_Commerce.Domain.Entities.Marketing;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Application.Features.Coupons.Specifications;

/// <summary>Lookup by code (unique index IX_Coupons_Code).</summary>
internal sealed class CouponByCodeSpecification : Specification<Coupon>
{
    public CouponByCodeSpecification(string code, bool tracking = false) : base(c => c.Code == code)
    {
        if (tracking) EnableTracking();
    }
}

internal sealed class CouponByIdSpecification : Specification<Coupon>
{
    public CouponByIdSpecification(int id, bool tracking = false) : base(c => c.Id == id)
    {
        if (tracking) EnableTracking();
    }
}

internal sealed class CouponsPageSpecification : Specification<Coupon>
{
    public CouponsPageSpecification() { }

    public CouponsPageSpecification(int pageIndex, int pageSize)
    {
        AddOrderByDescending(c => c.Id);
        ApplyPaging(pageIndex, pageSize);
    }
}
