using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.PurchaseOrders.Queries.GetPurchaseOrderById;

public sealed record GetPurchaseOrderByIdQuery(int Id) : IQuery<PurchaseOrderDto>;
