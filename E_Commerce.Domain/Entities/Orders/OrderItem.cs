using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Orders;

public class OrderItem : BaseEntity<int>
{
    public Guid OrderId { get; set; }

    /// <summary>Snapshot of the product at checkout time.</summary>
    public ProductItemOrdered ItemOrdered { get; set; } = default!;

    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

/// <summary>Owned value object: product info copied into the order.</summary>
public class ProductItemOrdered
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = default!;
    public string PictureUrl { get; set; } = default!;
}
