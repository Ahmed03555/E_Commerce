using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Purchasing;

namespace E_Commerce.Application.Features.PurchaseOrders.Queries.GetPurchaseOrderById;

internal sealed class GetPurchaseOrderByIdQueryHandler(IReadRepository<PurchaseOrder> purchaseOrders)
    : IQueryHandler<GetPurchaseOrderByIdQuery, PurchaseOrderDto>
{
    public async Task<Result<PurchaseOrderDto>> Handle(GetPurchaseOrderByIdQuery query, CancellationToken ct)
    {
        var dto = await purchaseOrders.FirstOrDefaultAsync(
            new PurchaseOrderByIdSpecification(query.Id), PurchaseOrderProjections.ToDto, ct);
        return dto is null ? PurchaseOrderErrors.NotFound(query.Id) : dto;
    }
}
