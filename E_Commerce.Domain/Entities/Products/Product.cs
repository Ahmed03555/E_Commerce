using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Products;

public class Product : AuditableEntity<int>, ISoftDeletable
{
    public string Name { get; set; } = default!;
    public string Description { get; set; } = default!;

    /// <summary>Relative path under /Files (e.g. Images/Products/x.jpg).</summary>
    public string PictureUrl { get; set; } = default!;

    public decimal Price { get; set; }

    /// <summary>Stock keeping unit (unique, optional).</summary>
    public string? Sku { get; set; }

    public ProductBrand ProductBrand { get; set; } = default!;
    public int BrandId { get; set; }

    public ProductType ProductType { get; set; } = default!;
    public int TypeId { get; set; }

    // ---------- Inventory (ERP) ----------
    public int StockQuantity { get; private set; }

    /// <summary>When stock drops to this level the product appears in the low-stock report.</summary>
    public int ReorderLevel { get; set; } = 5;

    public bool IsActive { get; set; } = true;

    // ---------- Reviews (denormalized for fast listing, no extra JOIN) ----------
    public double AverageRating { get; private set; }
    public int ReviewCount { get; private set; }

    // ---------- Soft delete ----------
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    public bool IsLowStock => StockQuantity <= ReorderLevel;

    public void SoftDelete(DateTimeOffset now)
    {
        IsDeleted = true;
        IsActive = false;
        DeletedAt = now;
    }

    public void SetInitialStock(int quantity)
    {
        if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        StockQuantity = quantity;
    }

    /// <summary>Adds (positive) or removes (negative) stock. Returns false if it would go below zero.</summary>
    public bool AdjustStock(int delta)
    {
        if (StockQuantity + delta < 0) return false;
        StockQuantity += delta;
        return true;
    }

    /// <summary>Recalculates the running average when a new review is added.</summary>
    public void ChangeRating(int oldRating, int newRating)
    {
        if (ReviewCount == 0) return;
        AverageRating = Math.Round(((AverageRating * ReviewCount) - oldRating + newRating) / ReviewCount, 2);
    }

    public void RemoveRating(int rating)
    {
        if (ReviewCount <= 1)
        {
            (AverageRating, ReviewCount) = (0, 0);
            return;
        }

        AverageRating = Math.Round(((AverageRating * ReviewCount) - rating) / (ReviewCount - 1), 2);
        ReviewCount--;
    }

    public void ApplyNewRating(int rating)
    {
        AverageRating = Math.Round(((AverageRating * ReviewCount) + rating) / (ReviewCount + 1), 2);
        ReviewCount++;
    }
}
