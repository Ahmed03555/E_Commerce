using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Products;

/// <summary>All product-related errors in one place (no magic strings in handlers).</summary>
internal static class ProductErrors
{
    public static Error NotFound(int id) => Error.NotFound("Product.NotFound", $"Product with id {id} was not found.");
    public static Error BrandNotFound(int id) => Error.NotFound("Brand.NotFound", $"Brand with id {id} was not found.");
    public static Error TypeNotFound(int id) => Error.NotFound("Type.NotFound", $"Type with id {id} was not found.");
    public static Error DuplicateSku(string sku) => Error.Conflict("Product.DuplicateSku", $"SKU '{sku}' is already used.");
    public static Error DuplicateName(string name) => Error.Conflict("Catalog.DuplicateName", $"'{name}' already exists.");
    public static Error AlreadyReviewed => Error.Conflict("Review.AlreadyExists", "You have already reviewed this product.");
    public static Error InvalidImage(string reason) => Error.Validation("Product.InvalidImage", reason);
    public static readonly Error ReviewNotFound = Error.NotFound("Review.NotFound", "Review was not found.");
}
