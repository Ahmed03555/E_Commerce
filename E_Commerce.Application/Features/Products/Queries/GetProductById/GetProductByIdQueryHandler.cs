using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Queries.GetProductById;

internal sealed class GetProductByIdQueryHandler(IReadRepository<Product> products, IImageUrlBuilder urls)
    : IQueryHandler<GetProductByIdQuery, ProductDto>
{
    public async Task<Result<ProductDto>> Handle(GetProductByIdQuery query, CancellationToken ct)
    {
        var product = await products.FirstOrDefaultAsync(
            new ProductByIdSpecification(query.Id), ProductProjections.ToDto, ct);

        if (product is null)
            return ProductErrors.NotFound(query.Id);

        return product with { PictureUrl = urls.Build(product.PictureUrl) };
    }
}
