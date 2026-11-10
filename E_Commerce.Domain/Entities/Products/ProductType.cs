using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Products;

/// <summary>Product category (e.g. Jackets, Shoes).</summary>
public class ProductType : BaseEntity<int>
{
    public string Name { get; set; } = default!;
}
