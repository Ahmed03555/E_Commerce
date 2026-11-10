using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Products;

/// <summary>Customer rating (1..5) + optional comment. One review per user per product.</summary>
public class ProductReview : BaseEntity<int>
{
    public int ProductId { get; set; }
    public string UserEmail { get; set; } = default!;
    public string DisplayName { get; set; } = default!;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
