using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Products.Commands.CreateProduct;

/// <summary>Admin: add a product to the catalog (with its opening stock).</summary>
public sealed record CreateProductCommand : ICommand<int>, ICacheInvalidator
{
    [Required, StringLength(100)] public string Name { get; init; } = default!;
    [Required, StringLength(580)] public string Description { get; init; } = default!;
    [Range(0.01, 1_000_000)] public decimal Price { get; init; }
    [Range(1, int.MaxValue)] public int BrandId { get; init; }
    [Range(1, int.MaxValue)] public int TypeId { get; init; }
    [StringLength(50)] public string? Sku { get; init; }
    [StringLength(180)] public string? PictureUrl { get; init; }
    [Range(0, 1_000_000)] public int InitialStock { get; init; }
    [Range(0, 100_000)] public int ReorderLevel { get; init; } = 5;

    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Products];
}
