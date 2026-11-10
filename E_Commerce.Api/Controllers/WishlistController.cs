using E_Commerce.Application.Features.Wishlist;
using E_Commerce.Application.Features.Wishlist.Commands.AddToWishlist;
using E_Commerce.Application.Features.Wishlist.Commands.RemoveFromWishlist;
using E_Commerce.Application.Features.Wishlist.Queries.GetWishlist;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers;

[Authorize]
[Route("api/wishlist")]
public sealed class WishlistController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WishlistItemDto>>> Get(CancellationToken ct) =>
        FromResult(await Sender.Send(new GetWishlistQuery(), ct));

    [HttpPost("{productId:int}")]
    public async Task<ActionResult> Add(int productId, CancellationToken ct) =>
        FromResult(await Sender.Send(new AddToWishlistCommand(productId), ct));

    [HttpDelete("{productId:int}")]
    public async Task<ActionResult> Remove(int productId, CancellationToken ct) =>
        FromResult(await Sender.Send(new RemoveFromWishlistCommand(productId), ct));
}
