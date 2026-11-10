using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Marketing;

/// <summary>Discount coupon (percentage or fixed amount) with limits.</summary>
public class Coupon : AuditableEntity<int>
{
    public string Code { get; set; } = default!;
    public DiscountType DiscountType { get; set; }
    public decimal Value { get; set; }
    public decimal MinimumOrderAmount { get; set; }
    public int? MaxUses { get; set; }
    public int UsedCount { get; private set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Validates the coupon for a sub total and returns the discount amount.</summary>
    public Result<decimal> CalculateDiscount(decimal subTotal, DateTimeOffset now)
    {
        if (!IsActive)
            return Error.Validation("Coupon.Inactive", "This coupon is not active.");
        if (ExpiresAt is not null && ExpiresAt <= now)
            return Error.Validation("Coupon.Expired", "This coupon has expired.");
        if (MaxUses is not null && UsedCount >= MaxUses)
            return Error.Validation("Coupon.UsageLimitReached", "This coupon has reached its usage limit.");
        if (subTotal < MinimumOrderAmount)
            return Error.Validation("Coupon.MinimumNotReached", $"Minimum order amount for this coupon is {MinimumOrderAmount}.");

        var discount = DiscountType == DiscountType.Percentage
            ? Math.Round(subTotal * Value / 100m, 2)
            : Value;

        return Math.Min(discount, subTotal); // never discount more than the sub total
    }

    public void MarkUsed() => UsedCount++;
}

public enum DiscountType
{
    Percentage = 0,
    FixedAmount = 1,
}
