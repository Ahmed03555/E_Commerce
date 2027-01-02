using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Products;
using E_Commerce.Domain.Entities.Products;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace E_Commerce.Application.Features.Products.Commands.UpdateMyReview;

public sealed record UpdateMyReviewCommand : ICommand<ReviewDto>, ICacheInvalidator
{
    [JsonIgnore] public int ProductId { get; init; }
    [Range(1, 5)] public int Rating { get; init; }
    [StringLength(1000)] public string? Comment { get; init; }

    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Products];
}
