using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Products;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.DeleteReview;

internal sealed class DeleteReviewCommandHandler(IUnitOfWork unitOfWork) : ICommandHandler<DeleteReviewCommand>
{
    public async Task<Result> Handle(DeleteReviewCommand command, CancellationToken ct)
    {
        var reviews = unitOfWork.Repository<ProductReview, int>();
        var review = await reviews.GetByIdAsync(command.ReviewId, ct);
        if (review is null) return ProductErrors.ReviewNotFound;

        var product = await unitOfWork.Repository<Product, int>().FirstOrDefaultAsync(
            new ProductByIdSpecification(review.ProductId, activeOnly: false, tracking: true), ct);
        product?.RemoveRating(review.Rating);
        reviews.Remove(review);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
