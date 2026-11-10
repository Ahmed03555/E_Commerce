using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Queries.GetProductReviews;

internal sealed class GetProductReviewsQueryHandler(IReadRepository<ProductReview> reviews)
    : IQueryHandler<GetProductReviewsQuery, PaginatedResult<ReviewDto>>
{
    public async Task<Result<PaginatedResult<ReviewDto>>> Handle(GetProductReviewsQuery query, CancellationToken ct)
    {
        var pageTask = reviews.ListAsync(
            new ReviewsByProductSpecification(query.ProductId, query.PageIndex, query.PageSize),
            r => new ReviewDto(r.Id, r.DisplayName, r.Rating, r.Comment, r.CreatedAt), ct);
        var countTask = reviews.CountAsync(new ReviewsByProductSpecification(query.ProductId), ct);

        await Task.WhenAll(pageTask, countTask);

        return new PaginatedResult<ReviewDto>(pageTask.Result, countTask.Result, query.PageIndex, query.PageSize);
    }
}
