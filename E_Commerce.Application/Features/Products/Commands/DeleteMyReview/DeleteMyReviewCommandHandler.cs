using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Features.Products;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.DeleteMyReview;

internal sealed class DeleteMyReviewCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    : ICommandHandler<DeleteMyReviewCommand>
{
    public async Task<Result> Handle(DeleteMyReviewCommand command, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var reviews = unitOfWork.Repository<ProductReview, int>();
        var review = await reviews.FirstOrDefaultAsync(new ReviewByUserSpecification(command.ProductId, email), ct);
        if (review is null) return ProductErrors.ReviewNotFound;

        var product = await unitOfWork.Repository<Product, int>().FirstOrDefaultAsync(
            new ProductByIdSpecification(command.ProductId, activeOnly: false, tracking: true), ct);
        product?.RemoveRating(review.Rating);
        reviews.Remove(review);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
