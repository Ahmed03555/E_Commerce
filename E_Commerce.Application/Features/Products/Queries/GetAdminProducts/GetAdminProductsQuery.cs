using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Products.Queries.GetAdminProducts;

/// <summary>Back-office product list (includes inactive products and stock info; never cached).</summary>
public sealed record GetAdminProductsQuery : PagedQuery, IQuery<PaginatedResult<AdminProductDto>>
{
    public int? BrandId { get; init; }
    public int? TypeId { get; init; }
    public string? Search { get; init; }
    public bool LowStockOnly { get; init; }
    public ProductSortOption Sort { get; init; } = ProductSortOption.Newest;
}
