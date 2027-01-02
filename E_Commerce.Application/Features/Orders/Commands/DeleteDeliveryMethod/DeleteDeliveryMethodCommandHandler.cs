using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Commands.DeleteDeliveryMethod;

internal sealed class DeleteDeliveryMethodCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteDeliveryMethodCommand>
{
    public async Task<Result> Handle(DeleteDeliveryMethodCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.Repository<DeliveryMethod, int>();
        var method = await repository.GetByIdAsync(command.Id, ct);
        if (method is null) return Error.NotFound("DeliveryMethod.NotFound", "Delivery method was not found.");

        repository.Remove(method); // used by an order → foreign key → 409
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
