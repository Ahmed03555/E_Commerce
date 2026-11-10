using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Wishlist.Commands.RemoveFromWishlist;

public sealed record RemoveFromWishlistCommand(int ProductId) : ICommand;
