using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Features.Products;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.UpdateMyReview;

internal sealed class UpdateMyReviewCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    : ICommandHandler<UpdateMyReviewCommand, ReviewDto>
{
    public async Task<Result<ReviewDto>> Handle(UpdateMyReviewCommand command, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var review = await unitOfWork.Repository<ProductReview, int>().FirstOrDefaultAsync(
            new ReviewByUserSpecification(command.ProductId, email), ct);
        var product = await unitOfWork.Repository<Product, int>().FirstOrDefaultAsync(
            new ProductByIdSpecification(command.ProductId, tracking: true), ct);
        if (review is null || product is null) return ProductErrors.ReviewNotFound;

        product.ChangeRating(review.Rating, command.Rating);
        review.Rating = command.Rating;
        review.Comment = command.Comment?.Trim();
        await unitOfWork.SaveChangesAsync(ct);

        return new ReviewDto(review.Id, review.DisplayName, review.Rating, review.Comment, review.CreatedAt);
    }
}
