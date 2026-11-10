using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Orders.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Queries.GetOrderById;

internal sealed class GetOrderByIdQueryHandler(IReadRepository<Order> orders, ICurrentUser currentUser, IImageUrlBuilder urls)
    : IQueryHandler<GetOrderByIdQuery, OrderDto>
{
    public async Task<Result<OrderDto>> Handle(GetOrderByIdQuery query, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var order = await orders.FirstOrDefaultAsync(
            new OrderByIdSpecification(query.Id, currentUser.IsAdmin ? null : email),
            OrderProjections.ToDto, ct);

        return order is null ? OrderErrors.NotFound(query.Id) : order.WithAbsoluteUrls(urls);
    }
}
