using E_Commerce.Domain.Entities.Products;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Application.Features.Products.Specifications;

internal sealed class ProductByIdSpecification : Specification<Product>
{
    public ProductByIdSpecification(int id, bool activeOnly = true, bool tracking = false)
        : base(p => p.Id == id)
    {
        if (activeOnly) And(p => p.IsActive);
        if (tracking) EnableTracking();
    }
}

internal sealed class ProductsByIdsSpecification(IReadOnlyCollection<int> ids)
    : Specification<Product>(p => ids.Contains(p.Id));

/// <summary>Autocomplete: "Name LIKE 'term%'" → index SEEK on IX_Products_Name (very fast).</summary>
internal sealed class ProductNameStartsWithSpecification : Specification<Product>
{
    public ProductNameStartsWithSpecification(string term, int take)
        : base(p => p.IsActive && p.Name.StartsWith(term))
    {
        AddOrderBy(p => p.Name);
        ApplyTake(take);
    }
}

/// <summary>Autocomplete fallback: "Name LIKE '%term%'" for the remaining slots.</summary>
internal sealed class ProductNameContainsSpecification : Specification<Product>
{
    public ProductNameContainsSpecification(string term, IReadOnlyCollection<int> excludeIds, int take)
        : base(p => p.IsActive && p.Name.Contains(term) && !excludeIds.Contains(p.Id))
    {
        AddOrderBy(p => p.Name);
        ApplyTake(take);
    }
}

internal sealed class ReviewsByProductSpecification : Specification<ProductReview>
{
    public ReviewsByProductSpecification(int productId, int pageIndex, int pageSize)
        : this(productId)
    {
        AddOrderByDescending(r => r.CreatedAt);
        ApplyPaging(pageIndex, pageSize);
    }

    public ReviewsByProductSpecification(int productId) : base(r => r.ProductId == productId) { }
}

internal sealed class ActiveProductsByIdsSpecification(IReadOnlyCollection<int> ids)
    : Specification<Product>(p => ids.Contains(p.Id) && p.IsActive);

internal sealed class RelatedProductsSpecification : Specification<Product>
{
    public RelatedProductsSpecification(int typeId, int excludeId, int take)
        : base(p => p.IsActive && p.TypeId == typeId && p.Id != excludeId)
    {
        AddOrderByDescending(p => p.AverageRating);
        ApplyTake(take);
    }
}

internal sealed class ReviewByUserSpecification : Specification<ProductReview>
{
    public ReviewByUserSpecification(int productId, string email)
        : base(r => r.ProductId == productId && r.UserEmail == email) => EnableTracking();
}
