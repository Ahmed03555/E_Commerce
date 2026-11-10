using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Features.Products;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Customers;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Wishlist.Commands.AddToWishlist;

internal sealed class AddToWishlistCommandHandler(
    IUnitOfWork unitOfWork,
    IReadRepository<Product> products,
    IReadRepository<WishlistItem> wishlist,
    ICurrentUser currentUser,
    TimeProvider clock)
    : ICommandHandler<AddToWishlistCommand>
{
    public async Task<Result> Handle(AddToWishlistCommand command, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var productExists = products.AnyAsync(p => p.Id == command.ProductId && p.IsActive, ct);
        var alreadyThere = wishlist.AnyAsync(w => w.UserEmail == email && w.ProductId == command.ProductId, ct);
        await Task.WhenAll(productExists, alreadyThere);

        if (!productExists.Result) return ProductErrors.NotFound(command.ProductId);
        if (alreadyThere.Result) return Result.Ok(); // idempotent

        unitOfWork.Repository<WishlistItem, int>().Add(new WishlistItem
        {
            UserEmail = email,
            ProductId = command.ProductId,
            AddedAt = clock.GetUtcNow(),
        });
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
