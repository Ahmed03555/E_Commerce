using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;

namespace E_Commerce.Application.Features.Basket.Commands.DeleteBasket;

internal sealed class DeleteBasketCommandHandler(IBasketRepository baskets) : ICommandHandler<DeleteBasketCommand>
{
    public async Task<Result> Handle(DeleteBasketCommand command, CancellationToken ct) =>
        await baskets.DeleteAsync(command.Id, ct) ? Result.Ok() : BasketErrors.NotFound(command.Id);
}
