namespace E_Commerce.Application.Features.Products;

public sealed record ProductDto(
    int Id,
    string Name,
    string Description,
    string PictureUrl,
    decimal Price,
    int BrandId,
    string ProductBrand,
    int TypeId,
    string ProductType,
    int StockQuantity,
    bool InStock,
    double AverageRating,
    int ReviewCount);

/// <summary>Admin view (includes ERP fields).</summary>
public sealed record AdminProductDto(
    int Id,
    string Name,
    string? Sku,
    string PictureUrl,
    decimal Price,
    string ProductBrand,
    string ProductType,
    int StockQuantity,
    int ReorderLevel,
    bool IsLowStock,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

/// <summary>Tiny payload for search-as-you-type (autocomplete).</summary>
public sealed record ProductSuggestionDto(int Id, string Name, string PictureUrl, decimal Price);

public sealed record BrandDto(int Id, string Name);

public sealed record TypeDto(int Id, string Name);

public sealed record ReviewDto(int Id, string DisplayName, int Rating, string? Comment, DateTimeOffset CreatedAt);

public enum ProductSortOption
{
    Newest = 0,
    NameAsc = 1,
    NameDesc = 2,
    PriceAsc = 3,
    PriceDesc = 4,
    TopRated = 5,
}
