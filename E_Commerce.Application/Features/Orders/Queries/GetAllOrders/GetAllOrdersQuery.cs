using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Queries.GetAllOrders;

/// <summary>Admin: every order with filters (status, customer, date range).</summary>
public sealed record GetAllOrdersQuery : PagedQuery, IQuery<PaginatedResult<OrderSummaryDto>>
{
    public OrderStatus? Status { get; init; }
    public string? BuyerEmail { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
