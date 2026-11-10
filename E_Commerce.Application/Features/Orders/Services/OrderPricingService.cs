using E_Commerce.Application.Features.Basket;
using E_Commerce.Application.Features.Coupons.Specifications;
using E_Commerce.Application.Features.Orders.Specifications;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Baskets;
using E_Commerce.Domain.Entities.Marketing;
using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Orders.Services;

internal sealed record PricedLine(int ProductId, string Name, string PictureUrl, decimal UnitPrice, int Quantity);

internal sealed record OrderPricing(
    IReadOnlyList<PricedLine> Lines,
    int DeliveryMethodId,
    decimal SubTotal,
    decimal Discount,
    decimal Shipping,
    string? CouponCode)
{
    public decimal Total => SubTotal - Discount + Shipping;
}

/// <summary>
/// Single source of truth for prices: used by BOTH the payment-intent and the order handlers,
/// so the amount charged by Stripe always equals the order total.
/// Prices always come from the database, never from the client basket.
/// </summary>
internal sealed class OrderPricingService(
    IReadRepository<Product> products,
    IReadRepository<DeliveryMethod> deliveryMethods,
    IReadRepository<Coupon> coupons,
    TimeProvider clock)
{
    private sealed record ProductPrice(int Id, string Name, string PictureUrl, decimal Price, bool IsActive, int Stock);

    public async Task<Result<OrderPricing>> PriceAsync(CustomerBasket basket, int deliveryMethodId, CancellationToken ct)
    {
        if (basket.Items.Count == 0) return BasketErrors.Empty;

        var ids = basket.Items.Select(i => i.Id).Distinct().ToList();
        var couponCode = string.IsNullOrWhiteSpace(basket.CouponCode) ? null : basket.CouponCode.Trim().ToUpperInvariant();

        // 3 independent reads → in parallel (each on its own pooled DbContext).
        var productsTask = products.ListAsync(
            new ProductsByIdsSpecification(ids),
            p => new ProductPrice(p.Id, p.Name, p.PictureUrl, p.Price, p.IsActive, p.StockQuantity), ct);
        var deliveryTask = deliveryMethods.FirstOrDefaultAsync(
            new DeliveryMethodByIdSpecification(deliveryMethodId), d => (decimal?)d.Price, ct);
        var couponTask = couponCode is null
            ? Task.FromResult<Coupon?>(null)
            : coupons.FirstOrDefaultAsync(new CouponByCodeSpecification(couponCode), c => c, ct);

        await Task.WhenAll(productsTask, deliveryTask, couponTask);

        if (deliveryTask.Result is not { } shipping) return OrderErrors.DeliveryMethodNotFound(deliveryMethodId);

        var byId = productsTask.Result.ToDictionary(p => p.Id);
        var lines = new List<PricedLine>(basket.Items.Count);
        foreach (var item in basket.Items)
        {
            if (!byId.TryGetValue(item.Id, out var product) || !product.IsActive)
                return OrderErrors.ProductUnavailable(item.Id);
            if (product.Stock < item.Quantity)
                return OrderErrors.OutOfStock(product.Name);

            lines.Add(new PricedLine(product.Id, product.Name, product.PictureUrl, product.Price, item.Quantity));
        }

        var subTotal = lines.Sum(l => l.UnitPrice * l.Quantity);

        var discount = 0m;
        if (couponCode is not null)
        {
            if (couponTask.Result is not { } coupon) return OrderErrors.InvalidCoupon(couponCode);

            var calculated = coupon.CalculateDiscount(subTotal, clock.GetUtcNow());
            if (calculated.IsFailure) return Result<OrderPricing>.Fail(calculated.Errors);
            discount = calculated.Value;
        }

        return new OrderPricing(lines, deliveryMethodId, subTotal, discount, shipping, couponCode);
    }
}
