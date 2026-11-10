using E_Commerce.Domain.Entities.Inventory;

namespace E_Commerce.Application.Features.Inventory;

public sealed record StockMovementDto(
    long Id,
    int ProductId,
    int Quantity,
    StockMovementType Type,
    string? Reference,
    string? Note,
    string? CreatedBy,
    DateTimeOffset CreatedAt);

public sealed record LowStockItemDto(int ProductId, string Name, string? Sku, int StockQuantity, int ReorderLevel);
