using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Products.Queries.GetProductReviews;

public sealed record GetProductReviewsQuery : PagedQuery, IQuery<PaginatedResult<ReviewDto>>
{
    public int ProductId { get; init; }
}
