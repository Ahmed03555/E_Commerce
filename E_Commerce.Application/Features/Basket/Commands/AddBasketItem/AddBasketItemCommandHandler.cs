using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Application.Features.Products;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Baskets;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Basket.Commands.AddBasketItem;

internal sealed class AddBasketItemCommandHandler(
    IBasketRepository baskets, IReadRepository<Product> products, IImageUrlBuilder urls)
    : ICommandHandler<AddBasketItemCommand, BasketDto>
{
    public Task<Result<BasketDto>> Handle(AddBasketItemCommand command, CancellationToken ct) =>
        BasketEditor.EditAsync(baskets, command.BasketId!, createIfMissing: true, async basket =>
        {
            var product = await products.FirstOrDefaultAsync(
                new ProductByIdSpecification(command.ProductId),
                p => new { p.Id, p.Name, p.PictureUrl, p.Price, p.StockQuantity }, ct);
            if (product is null) return ProductErrors.NotFound(command.ProductId);

            var item = basket.Items.FirstOrDefault(i => i.Id == command.ProductId);
            if (item is null && basket.Items.Count >= BasketEditor.MaxLines) return BasketErrors.TooManyLines;

            var quantity = Math.Min((item?.Quantity ?? 0) + command.Quantity, BasketEditor.MaxQuantity);
            if (quantity > product.StockQuantity) return BasketErrors.OutOfStock;

            if (item is null) basket.Items.Add(item = new BasketItem { Id = product.Id });
            item.Name = product.Name;
            item.Price = product.Price;
            item.PictureUrl = urls.Build(product.PictureUrl);
            item.Quantity = quantity;
            return Result.Ok();
        }, ct);
}
