using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Wishlist.Commands.AddToWishlist;

public sealed record AddToWishlistCommand(int ProductId) : ICommand;
