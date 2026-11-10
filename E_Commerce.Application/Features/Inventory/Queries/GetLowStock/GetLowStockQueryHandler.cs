using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Inventory.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Inventory.Queries.GetLowStock;

internal sealed class GetLowStockQueryHandler(IReadRepository<Product> products)
    : IQueryHandler<GetLowStockQuery, IReadOnlyList<LowStockItemDto>>
{
    public async Task<Result<IReadOnlyList<LowStockItemDto>>> Handle(GetLowStockQuery query, CancellationToken ct) =>
        Result<IReadOnlyList<LowStockItemDto>>.Ok(await products.ListAsync(
            new LowStockSpecification(),
            p => new LowStockItemDto(p.Id, p.Name, p.Sku, p.StockQuantity, p.ReorderLevel), ct));
}
