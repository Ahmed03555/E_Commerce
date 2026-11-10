using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Coupons.Queries.GetCoupons;

public sealed record GetCouponsQuery : PagedQuery, IQuery<PaginatedResult<CouponDto>>;
