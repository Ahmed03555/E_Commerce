using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Inventory.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Inventory;

namespace E_Commerce.Application.Features.Inventory.Queries.GetStockMovements;

internal sealed class GetStockMovementsQueryHandler(IReadRepository<StockMovement> movements)
    : IQueryHandler<GetStockMovementsQuery, PaginatedResult<StockMovementDto>>
{
    public async Task<Result<PaginatedResult<StockMovementDto>>> Handle(GetStockMovementsQuery query, CancellationToken ct)
    {
        var pageTask = movements.ListAsync(
            new StockMovementsSpecification(query.ProductId, query.Type, query.PageIndex, query.PageSize),
            m => new StockMovementDto(m.Id, m.ProductId, m.Quantity, m.Type, m.Reference, m.Note, m.CreatedBy, m.CreatedAt),
            ct);
        var countTask = movements.CountAsync(new StockMovementsSpecification(query.ProductId, query.Type), ct);

        await Task.WhenAll(pageTask, countTask);
        return new PaginatedResult<StockMovementDto>(pageTask.Result, countTask.Result, query.PageIndex, query.PageSize);
    }
}
