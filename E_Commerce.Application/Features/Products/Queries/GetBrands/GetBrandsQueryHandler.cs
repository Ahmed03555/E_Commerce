using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Queries.GetBrands;

internal sealed class GetBrandsQueryHandler(IReadRepository<ProductBrand> brands)
    : IQueryHandler<GetBrandsQuery, IReadOnlyList<BrandDto>>
{
    public async Task<Result<IReadOnlyList<BrandDto>>> Handle(GetBrandsQuery query, CancellationToken ct) =>
        Result<IReadOnlyList<BrandDto>>.Ok(await brands.ListAsync(
            new AllSpecification<ProductBrand>(b => b.Name), b => new BrandDto(b.Id, b.Name), ct));
}
