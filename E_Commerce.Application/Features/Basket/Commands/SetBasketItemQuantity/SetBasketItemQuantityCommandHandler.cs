using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Baskets;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Basket.Commands.SetBasketItemQuantity;

internal sealed class SetBasketItemQuantityCommandHandler(IBasketRepository baskets, IReadRepository<Product> products)
    : ICommandHandler<SetBasketItemQuantityCommand, BasketDto>
{
    public Task<Result<BasketDto>> Handle(SetBasketItemQuantityCommand command, CancellationToken ct) =>
        BasketEditor.EditAsync(baskets, command.BasketId!, createIfMissing: false, async basket =>
        {
            var item = basket.Items.FirstOrDefault(i => i.Id == command.ProductId);
            if (item is null) return BasketErrors.ItemNotFound;

            if (!await products.AnyAsync(
                    p => p.Id == command.ProductId && p.IsActive && p.StockQuantity >= command.Quantity, ct))
                return BasketErrors.OutOfStock;

            item.Quantity = command.Quantity;
            return Result.Ok();
        }, ct);
}
