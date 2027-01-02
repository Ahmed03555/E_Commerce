using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Products;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Queries.GetProductsByIds;

internal sealed class GetProductsByIdsQueryHandler(IReadRepository<Product> products, IImageUrlBuilder urls)
    : IQueryHandler<GetProductsByIdsQuery, IReadOnlyList<ProductDto>>
{
    public async Task<Result<IReadOnlyList<ProductDto>>> Handle(GetProductsByIdsQuery query, CancellationToken ct)
    {
        var found = await products.ListAsync(
            new ActiveProductsByIdsSpecification(query.Ids.Distinct().ToList()), ProductProjections.ToDto, ct);

        return Result<IReadOnlyList<ProductDto>>.Ok(
            found.Select(p => p with { PictureUrl = urls.Build(p.PictureUrl) }).ToList());
    }
}
