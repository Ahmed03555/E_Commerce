using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Baskets;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Basket.Commands.RemoveBasketItem;

internal sealed class RemoveBasketItemCommandHandler(IBasketRepository baskets)
    : ICommandHandler<RemoveBasketItemCommand, BasketDto>
{
    public Task<Result<BasketDto>> Handle(RemoveBasketItemCommand command, CancellationToken ct) =>
        BasketEditor.EditAsync(baskets, command.BasketId, createIfMissing: false, basket => Task.FromResult(
            basket.Items.RemoveAll(i => i.Id == command.ProductId) > 0
                ? Result.Ok()
                : Result.Fail(BasketErrors.ItemNotFound)), ct);
}
