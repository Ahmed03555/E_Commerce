using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Purchasing;

namespace E_Commerce.Application.Features.Suppliers.Commands.CreateSupplier;

internal sealed class CreateSupplierCommandHandler(IUnitOfWork unitOfWork, IReadRepository<Supplier> suppliers)
    : ICommandHandler<CreateSupplierCommand, SupplierDto>
{
    public async Task<Result<SupplierDto>> Handle(CreateSupplierCommand command, CancellationToken ct)
    {
        var name = command.Name.Trim();
        if (await suppliers.AnyAsync(s => s.Name == name, ct))
            return Error.Conflict("Supplier.Duplicate", $"Supplier '{name}' already exists.");

        var supplier = new Supplier
        {
            Name = name,
            ContactName = command.ContactName,
            Email = command.Email,
            Phone = command.Phone,
            Address = command.Address,
        };

        unitOfWork.Repository<Supplier, int>().Add(supplier);
        await unitOfWork.SaveChangesAsync(ct);
        return supplier.ToDtoInMemory();
    }
}
