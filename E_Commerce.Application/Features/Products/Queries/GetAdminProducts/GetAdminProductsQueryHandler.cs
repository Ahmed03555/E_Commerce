using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Queries.GetAdminProducts;

internal sealed class GetAdminProductsQueryHandler(IReadRepository<Product> products, IImageUrlBuilder urls)
    : IQueryHandler<GetAdminProductsQuery, PaginatedResult<AdminProductDto>>
{
    public async Task<Result<PaginatedResult<AdminProductDto>>> Handle(GetAdminProductsQuery query, CancellationToken ct)
    {
        var filter = new ProductFilter(query.BrandId, query.TypeId, query.Search, null, null,
            IncludeInactive: true, LowStockOnly: query.LowStockOnly);

        var pageTask = products.ListAsync(
            new ProductFilterSpecification(filter, query.Sort, query.PageIndex, query.PageSize),
            ProductProjections.ToAdminDto, ct);
        var countTask = products.CountAsync(new ProductFilterSpecification(filter), ct);

        await Task.WhenAll(pageTask, countTask);

        var items = pageTask.Result.Select(p => p with { PictureUrl = urls.Build(p.PictureUrl) }).ToList();
        return new PaginatedResult<AdminProductDto>(items, countTask.Result, query.PageIndex, query.PageSize);
    }
}
