using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Features.Orders.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Queries.GetMyOrders;

internal sealed class GetMyOrdersQueryHandler(IReadRepository<Order> orders, ICurrentUser currentUser)
    : IQueryHandler<GetMyOrdersQuery, PaginatedResult<OrderSummaryDto>>
{
    public async Task<Result<PaginatedResult<OrderSummaryDto>>> Handle(GetMyOrdersQuery query, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var pageTask = orders.ListAsync(
            new OrdersFilterSpecification(email, query.Status, null, null, query.PageIndex, query.PageSize),
            OrderProjections.ToSummary, ct);
        var countTask = orders.CountAsync(new OrdersFilterSpecification(email, query.Status, null, null), ct);

        await Task.WhenAll(pageTask, countTask);
        return new PaginatedResult<OrderSummaryDto>(pageTask.Result, countTask.Result, query.PageIndex, query.PageSize);
    }
}
