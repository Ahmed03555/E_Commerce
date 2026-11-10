using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Queries.GetProducts;

internal sealed class GetProductsQueryHandler(IReadRepository<Product> products, IImageUrlBuilder urls)
    : IQueryHandler<GetProductsQuery, PaginatedResult<ProductDto>>
{
    public async Task<Result<PaginatedResult<ProductDto>>> Handle(GetProductsQuery query, CancellationToken ct)
    {
        var filter = new ProductFilter(query.BrandId, query.TypeId, query.Search, query.MinPrice, query.MaxPrice);

        // The page and the total count are independent → run them in PARALLEL
        // (each read uses its own pooled DbContext, so this is safe).
        var pageTask = products.ListAsync(
            new ProductFilterSpecification(filter, query.Sort, query.PageIndex, query.PageSize),
            ProductProjections.ToDto, ct);
        var countTask = products.CountAsync(new ProductFilterSpecification(filter), ct);

        await Task.WhenAll(pageTask, countTask);

        var items = pageTask.Result
            .Select(p => p with { PictureUrl = urls.Build(p.PictureUrl) })
            .ToList();

        return new PaginatedResult<ProductDto>(items, countTask.Result, query.PageIndex, query.PageSize);
    }
}
