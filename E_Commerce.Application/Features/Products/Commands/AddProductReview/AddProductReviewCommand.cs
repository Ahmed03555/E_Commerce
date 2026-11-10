using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Products.Commands.AddProductReview;

public sealed record AddProductReviewCommand : ICommand<ReviewDto>, ICacheInvalidator
{
    [JsonIgnore] public int ProductId { get; init; } // from the route

    [Range(1, 5)] public int Rating { get; init; }

    [StringLength(1000)] public string? Comment { get; init; }

    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Products];
}
