using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Suppliers.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Purchasing;

namespace E_Commerce.Application.Features.Suppliers.Commands.UpdateSupplier;

internal sealed class UpdateSupplierCommandHandler(IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateSupplierCommand, SupplierDto>
{
    public async Task<Result<SupplierDto>> Handle(UpdateSupplierCommand command, CancellationToken ct)
    {
        var supplier = await unitOfWork.Repository<Supplier, int>()
            .FirstOrDefaultAsync(new SupplierByIdSpecification(command.Id, tracking: true), ct);
        if (supplier is null) return SupplierErrors.NotFound(command.Id);

        supplier.Name = command.Name.Trim();
        supplier.ContactName = command.ContactName;
        supplier.Email = command.Email;
        supplier.Phone = command.Phone;
        supplier.Address = command.Address;
        supplier.IsActive = command.IsActive;

        await unitOfWork.SaveChangesAsync(ct);
        return supplier.ToDtoInMemory();
    }
}
