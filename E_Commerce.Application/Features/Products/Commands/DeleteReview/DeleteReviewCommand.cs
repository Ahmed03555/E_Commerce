using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.DeleteReview;

public sealed record DeleteReviewCommand(int ReviewId) : ICommand, ICacheInvalidator
{
    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Products];
}
