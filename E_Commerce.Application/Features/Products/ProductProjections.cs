using System.Linq.Expressions;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products;

/// <summary>
/// Projections translated to SQL by EF Core: only the listed columns are selected and
/// brand / type names come from a JOIN in the SAME query (no Include, no N+1).
/// PictureUrl is relative here; handlers turn it into a CDN URL afterwards.
/// </summary>
internal static class ProductProjections
{
    public static readonly Expression<Func<Product, ProductDto>> ToDto = p => new ProductDto(
        p.Id,
        p.Name,
        p.Description,
        p.PictureUrl,
        p.Price,
        p.BrandId,
        p.ProductBrand.Name,
        p.TypeId,
        p.ProductType.Name,
        p.StockQuantity,
        p.StockQuantity > 0,
        p.AverageRating,
        p.ReviewCount);

    public static readonly Expression<Func<Product, AdminProductDto>> ToAdminDto = p => new AdminProductDto(
        p.Id,
        p.Name,
        p.Sku,
        p.PictureUrl,
        p.Price,
        p.ProductBrand.Name,
        p.ProductType.Name,
        p.StockQuantity,
        p.ReorderLevel,
        p.StockQuantity <= p.ReorderLevel,
        p.IsActive,
        p.CreatedAt,
        p.UpdatedAt);

    public static readonly Expression<Func<Product, ProductSuggestionDto>> ToSuggestion =
        p => new ProductSuggestionDto(p.Id, p.Name, p.PictureUrl, p.Price);
}
