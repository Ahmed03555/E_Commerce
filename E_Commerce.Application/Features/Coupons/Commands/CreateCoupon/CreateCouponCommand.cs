using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Entities.Marketing;

namespace E_Commerce.Application.Features.Coupons.Commands.CreateCoupon;

public sealed record CreateCouponCommand : ICommand<CouponDto>
{
    [Required, StringLength(50, MinimumLength = 3), RegularExpression("^[A-Za-z0-9_-]+$")]
    public string Code { get; init; } = default!;

    public DiscountType DiscountType { get; init; } = DiscountType.Percentage;

    [Range(0.01, 1_000_000)] public decimal Value { get; init; }
    [Range(0, 1_000_000)] public decimal MinimumOrderAmount { get; init; }
    [Range(1, int.MaxValue)] public int? MaxUses { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
}
