using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Products;
using E_Commerce.Domain.Entities.Products;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace E_Commerce.Application.Features.Products.Commands.UpdateBrand;

public sealed record UpdateBrandCommand : ICommand<BrandDto>, ICacheInvalidator
{
    [JsonIgnore] public int Id { get; init; }
    [Required, StringLength(100)] public string Name { get; init; } = default!;

    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Catalog, CacheTags.Products];
}
