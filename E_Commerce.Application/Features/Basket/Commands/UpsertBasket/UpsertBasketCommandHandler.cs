using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Basket.Commands.UpsertBasket;

/// <summary>
/// Saves the basket after refreshing names / prices / pictures from the database,
/// so a client can never put a fake price in its basket.
/// </summary>
internal sealed class UpsertBasketCommandHandler(
    IBasketRepository baskets,
    IReadRepository<Product> products,
    IImageUrlBuilder urls)
    : ICommandHandler<UpsertBasketCommand, BasketDto>
{
    public async Task<Result<BasketDto>> Handle(UpsertBasketCommand command, CancellationToken ct)
    {
        var basket = command.Basket.ToEntity();

        // Over-posting guard: these fields belong to the server. Whatever the client sends is ignored.
        var stored = await baskets.GetAsync(basket.Id, ct);
        basket.PaymentIntentId = stored?.PaymentIntentId;
        basket.ClientSecret = stored?.ClientSecret;
        basket.ShippingPrice = stored?.ShippingPrice;

        // Merge duplicate lines of the same product.
        basket.Items = basket.Items
            .GroupBy(i => i.Id)
            .Select(g => { var first = g.First(); first.Quantity = Math.Min(g.Sum(x => x.Quantity), 100); return first; })
            .ToList();

        if (basket.Items.Count > 0)
        {
            var ids = basket.Items.Select(i => i.Id).ToList();
            var current = (await products.ListAsync(
                    new ProductsByIdsSpecification(ids),
                    p => new { p.Id, p.Name, p.PictureUrl, p.Price, p.IsActive }, ct))
                .Where(p => p.IsActive)
                .ToDictionary(p => p.Id);

            basket.Items.RemoveAll(i => !current.ContainsKey(i.Id)); // product deleted / disabled
            foreach (var item in basket.Items)
            {
                var product = current[item.Id];
                item.Name = product.Name;
                item.Price = product.Price;
                item.PictureUrl = urls.Build(product.PictureUrl);
            }
        }

        var saved = await baskets.UpsertAsync(basket, ct: ct);
        return saved is null ? BasketErrors.SaveFailed : saved.ToDto();
    }
}
