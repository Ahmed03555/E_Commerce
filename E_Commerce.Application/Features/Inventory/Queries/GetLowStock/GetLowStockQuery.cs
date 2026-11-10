using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Inventory.Queries.GetLowStock;

/// <summary>Products at / below their reorder level (what purchasing should reorder).</summary>
public sealed record GetLowStockQuery : IQuery<IReadOnlyList<LowStockItemDto>>;
