using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Orders.Queries.GetOrderById;

/// <summary>Order details. Customers can only read their own orders; admins can read any.</summary>
public sealed record GetOrderByIdQuery(Guid Id) : IQuery<OrderDto>;
