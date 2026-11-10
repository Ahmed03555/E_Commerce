using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Queries.GetTypes;

internal sealed class GetTypesQueryHandler(IReadRepository<ProductType> types)
    : IQueryHandler<GetTypesQuery, IReadOnlyList<TypeDto>>
{
    public async Task<Result<IReadOnlyList<TypeDto>>> Handle(GetTypesQuery query, CancellationToken ct) =>
        Result<IReadOnlyList<TypeDto>>.Ok(await types.ListAsync(
            new AllSpecification<ProductType>(t => t.Name), t => new TypeDto(t.Id, t.Name), ct));
}
