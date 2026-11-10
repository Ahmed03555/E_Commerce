using E_Commerce.Domain.Entities.Customers;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Application.Features.Wishlist;

public sealed record WishlistItemDto(int ProductId, string Name, string PictureUrl, decimal Price, bool InStock, DateTimeOffset AddedAt);

internal sealed class WishlistByUserSpecification : Specification<WishlistItem>
{
    public WishlistByUserSpecification(string email) : base(w => w.UserEmail == email)
    {
        AddOrderByDescending(w => w.AddedAt);
    }
}

internal sealed class WishlistItemSpecification : Specification<WishlistItem>
{
    public WishlistItemSpecification(string email, int productId)
        : base(w => w.UserEmail == email && w.ProductId == productId)
    {
        EnableTracking();
    }
}
