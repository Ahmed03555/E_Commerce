using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Customers;

namespace E_Commerce.Application.Features.Wishlist.Commands.RemoveFromWishlist;

internal sealed class RemoveFromWishlistCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    : ICommandHandler<RemoveFromWishlistCommand>
{
    public async Task<Result> Handle(RemoveFromWishlistCommand command, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var repository = unitOfWork.Repository<WishlistItem, int>();
        var item = await repository.FirstOrDefaultAsync(new WishlistItemSpecification(email, command.ProductId), ct);
        if (item is null) return Result.Ok();

        repository.Remove(item);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
