using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Wishlist.Queries.GetWishlist;

public sealed record GetWishlistQuery : IQuery<IReadOnlyList<WishlistItemDto>>;
