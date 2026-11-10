using E_Commerce.Application.Features.Orders.Services;
using E_Commerce.Domain.Entities.Baskets;
using E_Commerce.Domain.Entities.Marketing;
using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Tests.Application;

public class OrderPricingServiceTests
{
    private static OrderPricingService CreateService()
    {
        var shirt = new Product { Id = 1, Name = "Shirt", PictureUrl = "s.jpg", Price = 100, IsActive = true };
        shirt.SetInitialStock(10);
        var hidden = new Product { Id = 2, Name = "Hidden", PictureUrl = "h.jpg", Price = 50, IsActive = false };
        hidden.SetInitialStock(10);
        var scarce = new Product { Id = 3, Name = "Scarce", PictureUrl = "c.jpg", Price = 20, IsActive = true };
        scarce.SetInitialStock(1);

        return new OrderPricingService(
            new FakeReadRepository<Product>([shirt, hidden, scarce]),
            new FakeReadRepository<DeliveryMethod>([new DeliveryMethod { Id = 1, ShortName = "Std", Description = "d", DeliveryTime = "2d", Price = 10 }]),
            new FakeReadRepository<Coupon>([new Coupon { Code = "WELCOME10", DiscountType = DiscountType.Percentage, Value = 10 }]),
            TimeProvider.System);
    }

    private static CustomerBasket Basket(string? coupon, params (int Id, decimal FakePrice, int Qty)[] items) => new()
    {
        Id = "b1",
        CouponCode = coupon,
        Items = items.Select(i => new BasketItem { Id = i.Id, Name = "client name", Price = i.FakePrice, Quantity = i.Qty }).ToList(),
    };

    [Fact]
    public async Task Prices_come_from_the_database_not_from_the_client()
    {
        var result = await CreateService().PriceAsync(Basket(null, (1, 0.01m, 2)), deliveryMethodId: 1, default);

        Assert.True(result.IsSuccess);
        Assert.Equal(200m, result.Value.SubTotal);
        Assert.Equal(210m, result.Value.Total);
        Assert.Equal("Shirt", result.Value.Lines[0].Name);
    }

    [Fact]
    public async Task Coupon_is_applied_to_the_total()
    {
        var result = await CreateService().PriceAsync(Basket("welcome10", (1, 100, 2)), 1, default);

        Assert.Equal(20m, result.Value.Discount);
        Assert.Equal(190m, result.Value.Total);
        Assert.Equal("WELCOME10", result.Value.CouponCode);
    }

    [Fact]
    public async Task Unknown_coupon_fails()
    {
        var result = await CreateService().PriceAsync(Basket("NOPE", (1, 100, 1)), 1, default);
        Assert.Equal("Coupon.Invalid", result.FirstError.Code);
    }

    [Fact]
    public async Task Inactive_product_and_missing_stock_are_rejected()
    {
        var service = CreateService();

        Assert.Equal("Product.Unavailable", (await service.PriceAsync(Basket(null, (2, 50, 1)), 1, default)).FirstError.Code);
        Assert.Equal("Product.OutOfStock", (await service.PriceAsync(Basket(null, (3, 20, 2)), 1, default)).FirstError.Code);
    }

    [Fact]
    public async Task Unknown_delivery_method_fails()
    {
        var result = await CreateService().PriceAsync(Basket(null, (1, 100, 1)), deliveryMethodId: 99, default);
        Assert.Equal("DeliveryMethod.NotFound", result.FirstError.Code);
    }
}
