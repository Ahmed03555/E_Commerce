using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.AddProductReview;

internal sealed class AddProductReviewCommandHandler(
    IUnitOfWork unitOfWork,
    IReadRepository<ProductReview> reviews,
    ICurrentUser currentUser,
    TimeProvider clock)
    : ICommandHandler<AddProductReviewCommand, ReviewDto>
{
    public async Task<Result<ReviewDto>> Handle(AddProductReviewCommand command, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        if (await reviews.AnyAsync(r => r.ProductId == command.ProductId && r.UserEmail == email, ct))
            return ProductErrors.AlreadyReviewed;

        var product = await unitOfWork.Repository<Product, int>().FirstOrDefaultAsync(
            new ProductByIdSpecification(command.ProductId, tracking: true), ct);
        if (product is null) return ProductErrors.NotFound(command.ProductId);

        var review = new ProductReview
        {
            ProductId = product.Id,
            UserEmail = email,
            DisplayName = currentUser.UserName ?? email.Split('@')[0],
            Rating = command.Rating,
            Comment = command.Comment?.Trim(),
            CreatedAt = clock.GetUtcNow(),
        };

        unitOfWork.Repository<ProductReview, int>().Add(review);
        product.ApplyNewRating(command.Rating); // keeps AverageRating denormalized → no AVG() on listing
        await unitOfWork.SaveChangesAsync(ct);

        return new ReviewDto(review.Id, review.DisplayName, review.Rating, review.Comment, review.CreatedAt);
    }
}
