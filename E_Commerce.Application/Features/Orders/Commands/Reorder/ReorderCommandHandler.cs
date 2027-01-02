using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Application.Features.Orders.Specifications;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Baskets;
using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Orders.Commands.Reorder;

internal sealed class ReorderCommandHandler(
    IReadRepository<Order> orders,
    IReadRepository<Product> products,
    IBasketRepository baskets,
    ICurrentUser currentUser,
    IImageUrlBuilder urls)
    : ICommandHandler<ReorderCommand, BasketDto>
{
    public async Task<Result<BasketDto>> Handle(ReorderCommand command, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        // Filtered by owner (no IDOR); items come back in the same query.
        var lines = await orders.FirstOrDefaultAsync(
            new OrderByIdSpecification(command.OrderId, email),
            o => o.Items.Select(i => new { i.ItemOrdered.ProductId, i.Quantity }).ToList(), ct);
        if (lines is null) return Error.NotFound("Order.NotFound", "Order was not found.");

        var ids = lines.Select(l => l.ProductId).ToList();
        var current = await products.ListAsync( // ONE query for all lines
            new ActiveProductsByIdsSpecification(ids),
            p => new { p.Id, p.Name, p.PictureUrl, p.Price, p.StockQuantity }, ct);

        return await BasketEditor.EditAsync(baskets, command.BasketId, createIfMissing: true, basket =>
        {
            var added = 0;
            foreach (var product in current.Where(p => p.StockQuantity > 0))
            {
                var item = basket.Items.FirstOrDefault(i => i.Id == product.Id);
                if (item is null && basket.Items.Count >= BasketEditor.MaxLines) continue;
                if (item is null) basket.Items.Add(item = new BasketItem { Id = product.Id });

                var wanted = item.Quantity + lines.Where(l => l.ProductId == product.Id).Sum(l => l.Quantity);
                item.Quantity = Math.Min(wanted, Math.Min(product.StockQuantity, BasketEditor.MaxQuantity));
                item.Name = product.Name;
                item.Price = product.Price; // today's price, not the old one
                item.PictureUrl = urls.Build(product.PictureUrl);
                added++;
            }

            return Task.FromResult(added > 0 ? Result.Ok() : Result.Fail(BasketErrors.OutOfStock));
        }, ct);
    }
}
