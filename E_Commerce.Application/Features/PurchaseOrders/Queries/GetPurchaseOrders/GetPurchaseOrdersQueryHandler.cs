using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Purchasing;

namespace E_Commerce.Application.Features.PurchaseOrders.Queries.GetPurchaseOrders;

internal sealed class GetPurchaseOrdersQueryHandler(IReadRepository<PurchaseOrder> purchaseOrders)
    : IQueryHandler<GetPurchaseOrdersQuery, PaginatedResult<PurchaseOrderSummaryDto>>
{
    public async Task<Result<PaginatedResult<PurchaseOrderSummaryDto>>> Handle(GetPurchaseOrdersQuery query, CancellationToken ct)
    {
        var pageTask = purchaseOrders.ListAsync(
            new PurchaseOrdersFilterSpecification(query.SupplierId, query.Status, query.PageIndex, query.PageSize),
            PurchaseOrderProjections.ToSummary, ct);
        var countTask = purchaseOrders.CountAsync(new PurchaseOrdersFilterSpecification(query.SupplierId, query.Status), ct);

        await Task.WhenAll(pageTask, countTask);
        return new PaginatedResult<PurchaseOrderSummaryDto>(pageTask.Result, countTask.Result, query.PageIndex, query.PageSize);
    }
}
