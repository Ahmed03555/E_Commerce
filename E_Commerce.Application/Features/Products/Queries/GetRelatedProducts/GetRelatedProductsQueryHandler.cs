using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Products;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Queries.GetRelatedProducts;

internal sealed class GetRelatedProductsQueryHandler(IReadRepository<Product> products, IImageUrlBuilder urls)
    : IQueryHandler<GetRelatedProductsQuery, IReadOnlyList<ProductDto>>
{
    public async Task<Result<IReadOnlyList<ProductDto>>> Handle(GetRelatedProductsQuery query, CancellationToken ct)
    {
        var typeId = await products.FirstOrDefaultAsync(
            new ProductByIdSpecification(query.ProductId), p => (int?)p.TypeId, ct);
        if (typeId is null) return ProductErrors.NotFound(query.ProductId);

        var related = await products.ListAsync(
            new RelatedProductsSpecification(typeId.Value, query.ProductId, query.Take), ProductProjections.ToDto, ct);

        return Result<IReadOnlyList<ProductDto>>.Ok(
            related.Select(p => p with { PictureUrl = urls.Build(p.PictureUrl) }).ToList());
    }
}
