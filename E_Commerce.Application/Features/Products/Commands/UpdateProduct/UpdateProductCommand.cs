using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Products.Commands.UpdateProduct;

/// <summary>Admin: edit product data (stock is changed through the Inventory endpoints).</summary>
public sealed record UpdateProductCommand : ICommand, ICacheInvalidator
{
    [JsonIgnore] public int Id { get; init; } // taken from the route

    [Required, StringLength(100)] public string Name { get; init; } = default!;
    [Required, StringLength(580)] public string Description { get; init; } = default!;
    [Range(0.01, 1_000_000)] public decimal Price { get; init; }
    [Range(1, int.MaxValue)] public int BrandId { get; init; }
    [Range(1, int.MaxValue)] public int TypeId { get; init; }
    [StringLength(50)] public string? Sku { get; init; }
    [Range(0, 100_000)] public int ReorderLevel { get; init; } = 5;
    public bool IsActive { get; init; } = true;

    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Products];
}
