using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Coupons.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Marketing;

namespace E_Commerce.Application.Features.Coupons.Queries.GetCoupons;

internal sealed class GetCouponsQueryHandler(IReadRepository<Coupon> coupons)
    : IQueryHandler<GetCouponsQuery, PaginatedResult<CouponDto>>
{
    public async Task<Result<PaginatedResult<CouponDto>>> Handle(GetCouponsQuery query, CancellationToken ct)
    {
        var pageTask = coupons.ListAsync(new CouponsPageSpecification(query.PageIndex, query.PageSize), CouponProjections.ToDto, ct);
        var countTask = coupons.CountAsync(new CouponsPageSpecification(), ct);
        await Task.WhenAll(pageTask, countTask);
        return new PaginatedResult<CouponDto>(pageTask.Result, countTask.Result, query.PageIndex, query.PageSize);
    }
}
