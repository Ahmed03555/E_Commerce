using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Orders;

public class DeliveryMethod : BaseEntity<int>
{
    public decimal Price { get; set; }
    public string ShortName { get; set; } = default!;
    public string Description { get; set; } = default!;
    public string DeliveryTime { get; set; } = default!;
}
