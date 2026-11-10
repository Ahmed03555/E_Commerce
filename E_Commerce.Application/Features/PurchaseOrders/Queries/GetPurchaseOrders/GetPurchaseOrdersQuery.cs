using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Entities.Purchasing;

namespace E_Commerce.Application.Features.PurchaseOrders.Queries.GetPurchaseOrders;

public sealed record GetPurchaseOrdersQuery : PagedQuery, IQuery<PaginatedResult<PurchaseOrderSummaryDto>>
{
    public int? SupplierId { get; init; }
    public PurchaseOrderStatus? Status { get; init; }
}
