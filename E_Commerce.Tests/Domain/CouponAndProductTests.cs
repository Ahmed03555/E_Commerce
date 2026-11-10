using E_Commerce.Domain.Entities.Marketing;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Tests.Domain;

public class CouponTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(200, 10, 20)]   // 10 % of 200
    [InlineData(99.99, 10, 10)] // rounded to 2 decimals
    public void Percentage_coupon_discount(decimal subTotal, decimal percent, decimal expected)
    {
        var coupon = new Coupon { Code = "P", DiscountType = DiscountType.Percentage, Value = percent };
        Assert.Equal(expected, coupon.CalculateDiscount(subTotal, Now).Value);
    }

    [Fact]
    public void Fixed_coupon_never_exceeds_the_sub_total()
    {
        var coupon = new Coupon { Code = "F", DiscountType = DiscountType.FixedAmount, Value = 50 };
        Assert.Equal(30m, coupon.CalculateDiscount(30, Now).Value);
    }

    [Fact]
    public void Expired_coupon_is_rejected()
    {
        var coupon = new Coupon { Code = "E", Value = 10, ExpiresAt = Now.AddDays(-1) };
        Assert.Equal("Coupon.Expired", coupon.CalculateDiscount(100, Now).FirstError.Code);
    }

    [Fact]
    public void Minimum_amount_is_enforced()
    {
        var coupon = new Coupon { Code = "M", Value = 10, MinimumOrderAmount = 150 };
        Assert.Equal("Coupon.MinimumNotReached", coupon.CalculateDiscount(100, Now).FirstError.Code);
    }

    [Fact]
    public void Usage_limit_is_enforced()
    {
        var coupon = new Coupon { Code = "U", Value = 10, MaxUses = 1 };
        coupon.MarkUsed();
        Assert.Equal("Coupon.UsageLimitReached", coupon.CalculateDiscount(100, Now).FirstError.Code);
    }
}

public class ProductTests
{
    [Fact]
    public void Stock_never_goes_negative()
    {
        var product = new Product { Name = "P" };
        product.SetInitialStock(3);

        Assert.False(product.AdjustStock(-5));
        Assert.Equal(3, product.StockQuantity);
        Assert.True(product.AdjustStock(-3));
        Assert.Equal(0, product.StockQuantity);
    }

    [Fact]
    public void Low_stock_flag_uses_the_reorder_level()
    {
        var product = new Product { Name = "P", ReorderLevel = 5 };
        product.SetInitialStock(5);
        Assert.True(product.IsLowStock);
    }

    [Fact]
    public void Average_rating_is_updated_incrementally()
    {
        var product = new Product { Name = "P" };
        product.ApplyNewRating(5);
        product.ApplyNewRating(4);
        product.ApplyNewRating(3);

        Assert.Equal(4.0, product.AverageRating);
        Assert.Equal(3, product.ReviewCount);
    }

    [Fact]
    public void Soft_delete_hides_and_deactivates()
    {
        var product = new Product { Name = "P" };
        product.SoftDelete(DateTimeOffset.UtcNow);
        Assert.True(product.IsDeleted);
        Assert.False(product.IsActive);
        Assert.NotNull(product.DeletedAt);
    }
}
