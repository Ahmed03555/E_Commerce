using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Entities.Inventory;

namespace E_Commerce.Application.Features.Inventory.Queries.GetStockMovements;

/// <summary>Inventory ledger (who changed the stock, when, why).</summary>
public sealed record GetStockMovementsQuery : PagedQuery, IQuery<PaginatedResult<StockMovementDto>>
{
    public int? ProductId { get; init; }
    public StockMovementType? Type { get; init; }
}
