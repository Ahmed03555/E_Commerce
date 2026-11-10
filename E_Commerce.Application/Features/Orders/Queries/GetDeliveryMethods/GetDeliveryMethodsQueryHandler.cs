using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Queries.GetDeliveryMethods;

internal sealed class GetDeliveryMethodsQueryHandler(IReadRepository<DeliveryMethod> deliveryMethods)
    : IQueryHandler<GetDeliveryMethodsQuery, IReadOnlyList<DeliveryMethodDto>>
{
    public async Task<Result<IReadOnlyList<DeliveryMethodDto>>> Handle(GetDeliveryMethodsQuery query, CancellationToken ct) =>
        Result<IReadOnlyList<DeliveryMethodDto>>.Ok(await deliveryMethods.ListAsync(
            new AllSpecification<DeliveryMethod>(d => d.Price),
            d => new DeliveryMethodDto(d.Id, d.ShortName, d.Description, d.DeliveryTime, d.Price), ct));
}
