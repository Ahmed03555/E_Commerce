using E_Commerce.Domain.Entities.Inventory;
using E_Commerce.Domain.Entities.Products;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Application.Features.Inventory.Specifications;

internal sealed class StockMovementsSpecification : Specification<StockMovement>
{
    public StockMovementsSpecification(int? productId, StockMovementType? type)
    {
        if (productId is { } id) And(m => m.ProductId == id);
        if (type is { } t) And(m => m.Type == t);
    }

    public StockMovementsSpecification(int? productId, StockMovementType? type, int pageIndex, int pageSize)
        : this(productId, type)
    {
        AddOrderByDescending(m => m.CreatedAt);
        ApplyPaging(pageIndex, pageSize);
    }
}

internal sealed class LowStockSpecification : Specification<Product>
{
    public LowStockSpecification(int take = 200)
        : base(p => p.IsActive && p.StockQuantity <= p.ReorderLevel)
    {
        AddOrderBy(p => p.StockQuantity);
        ApplyTake(take);
    }
}
