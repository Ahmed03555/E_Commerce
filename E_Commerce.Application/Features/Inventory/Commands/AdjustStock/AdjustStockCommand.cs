using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Inventory.Commands.AdjustStock;

/// <summary>Admin: manual stock correction (stock count, damaged goods ...). Quantity can be negative.</summary>
public sealed record AdjustStockCommand : ICommand<int>, ICacheInvalidator
{
    [JsonIgnore] public int ProductId { get; init; }

    [Range(-1_000_000, 1_000_000)] public int Quantity { get; init; }

    [Required, StringLength(250)] public string Reason { get; init; } = default!;

    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Products];
}
