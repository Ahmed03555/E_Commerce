using E_Commerce.Domain.Entities.Products;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Application.Features.Products.Specifications;

public sealed record ProductFilter(
    int? BrandId,
    int? TypeId,
    string? Search,
    decimal? MinPrice,
    decimal? MaxPrice,
    bool IncludeInactive = false,
    bool LowStockOnly = false);

/// <summary>Dynamic product filter. Only the filters that were sent end up in the SQL WHERE.</summary>
internal sealed class ProductFilterSpecification : Specification<Product>
{
    public ProductFilterSpecification(ProductFilter filter)
    {
        if (!filter.IncludeInactive) And(p => p.IsActive);
        if (filter.BrandId is { } brandId) And(p => p.BrandId == brandId);
        if (filter.TypeId is { } typeId) And(p => p.TypeId == typeId);
        if (filter.MinPrice is { } min) And(p => p.Price >= min);
        if (filter.MaxPrice is { } max) And(p => p.Price <= max);
        if (filter.LowStockOnly) And(p => p.StockQuantity <= p.ReorderLevel);

        var search = filter.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
            And(p => p.Name.Contains(search) || p.Description.Contains(search));
    }

    /// <summary>Same filter + sorting + paging (the count query uses the filter only).</summary>
    public ProductFilterSpecification(ProductFilter filter, ProductSortOption sort, int pageIndex, int pageSize)
        : this(filter)
    {
        switch (sort)
        {
            case ProductSortOption.NameAsc: AddOrderBy(p => p.Name); break;
            case ProductSortOption.NameDesc: AddOrderByDescending(p => p.Name); break;
            case ProductSortOption.PriceAsc: AddOrderBy(p => p.Price); break;
            case ProductSortOption.PriceDesc: AddOrderByDescending(p => p.Price); break;
            case ProductSortOption.TopRated: AddOrderByDescending(p => p.AverageRating); break;
            default: AddOrderByDescending(p => p.Id); break;
        }

        AddOrderBy(p => p.Id); // stable tie-breaker → deterministic pages
        ApplyPaging(pageIndex, pageSize);
    }
}
