using E_Commerce.Domain.Common;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Domain.Entities.Customers;

public class WishlistItem : BaseEntity<int>
{
    public string UserEmail { get; set; } = default!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = default!;
    public DateTimeOffset AddedAt { get; set; }
}
