namespace E_Commerce.Domain.Entities.Baskets;

/// <summary>Shopping basket stored as JSON in Redis.</summary>
public class CustomerBasket
{
    public string Id { get; set; } = default!;
    public List<BasketItem> Items { get; set; } = [];
    public int? DeliveryMethodId { get; set; }
    public decimal? ShippingPrice { get; set; }
    public string? CouponCode { get; set; }
    public string? PaymentIntentId { get; set; }
    public string? ClientSecret { get; set; }
}

public class BasketItem
{
    public int Id { get; set; } // product id
    public string Name { get; set; } = default!;
    public string PictureUrl { get; set; } = default!;
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}
