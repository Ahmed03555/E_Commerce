using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Customers;

namespace E_Commerce.Application.Features.Wishlist.Queries.GetWishlist;

internal sealed class GetWishlistQueryHandler(IReadRepository<WishlistItem> wishlist, ICurrentUser currentUser, IImageUrlBuilder urls)
    : IQueryHandler<GetWishlistQuery, IReadOnlyList<WishlistItemDto>>
{
    public async Task<Result<IReadOnlyList<WishlistItemDto>>> Handle(GetWishlistQuery query, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        // Product data comes from a JOIN in the same query (no N+1).
        var items = await wishlist.ListAsync(
            new WishlistByUserSpecification(email),
            w => new WishlistItemDto(w.ProductId, w.Product.Name, w.Product.PictureUrl, w.Product.Price,
                w.Product.StockQuantity > 0, w.AddedAt),
            ct);

        return Result<IReadOnlyList<WishlistItemDto>>.Ok(
            items.Select(i => i with { PictureUrl = urls.Build(i.PictureUrl) }).ToList());
    }
}
