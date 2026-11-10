using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Orders.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Queries.GetAllOrders;

internal sealed class GetAllOrdersQueryHandler(IReadRepository<Order> orders)
    : IQueryHandler<GetAllOrdersQuery, PaginatedResult<OrderSummaryDto>>
{
    public async Task<Result<PaginatedResult<OrderSummaryDto>>> Handle(GetAllOrdersQuery query, CancellationToken ct)
    {
        var email = query.BuyerEmail?.Trim();

        var pageTask = orders.ListAsync(
            new OrdersFilterSpecification(email, query.Status, query.From, query.To, query.PageIndex, query.PageSize),
            OrderProjections.ToSummary, ct);
        var countTask = orders.CountAsync(new OrdersFilterSpecification(email, query.Status, query.From, query.To), ct);

        await Task.WhenAll(pageTask, countTask);
        return new PaginatedResult<OrderSummaryDto>(pageTask.Result, countTask.Result, query.PageIndex, query.PageSize);
    }
}
