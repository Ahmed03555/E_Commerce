using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Coupons.Queries.ValidateCoupon;

/// <summary>Lets the cart page preview a coupon before checkout.</summary>
public sealed record ValidateCouponQuery : IQuery<CouponValidationDto>
{
    [Required, StringLength(50)] public string Code { get; init; } = default!;
    [Range(0, 10_000_000)] public decimal SubTotal { get; init; }
}
