using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Queries.GetMyOrders;

/// <summary>Order history of the logged-in customer (paginated, newest first).</summary>
public sealed record GetMyOrdersQuery : PagedQuery, IQuery<PaginatedResult<OrderSummaryDto>>
{
    public OrderStatus? Status { get; init; }
}
