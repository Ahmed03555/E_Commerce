using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Orders;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Commands.SaveDeliveryMethod;

internal sealed class SaveDeliveryMethodCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<SaveDeliveryMethodCommand, DeliveryMethodDto>
{
    public async Task<Result<DeliveryMethodDto>> Handle(SaveDeliveryMethodCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.Repository<DeliveryMethod, int>();
        var method = command.Id is { } id ? await repository.GetByIdAsync(id, ct) : new DeliveryMethod();
        if (method is null) return Error.NotFound("DeliveryMethod.NotFound", "Delivery method was not found.");

        method.ShortName = command.Input.ShortName.Trim();
        method.Description = command.Input.Description.Trim();
        method.DeliveryTime = command.Input.DeliveryTime.Trim();
        method.Price = command.Input.Price;

        if (command.Id is null) repository.Add(method);
        else repository.Update(method);
        await unitOfWork.SaveChangesAsync(ct);

        return new DeliveryMethodDto(method.Id, method.ShortName, method.Description, method.DeliveryTime, method.Price);
    }
}
