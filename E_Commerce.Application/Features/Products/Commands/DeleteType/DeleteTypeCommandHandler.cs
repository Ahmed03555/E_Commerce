using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.DeleteType;

internal sealed class DeleteTypeCommandHandler(IUnitOfWork unitOfWork, IReadRepository<Product> products)
    : ICommandHandler<DeleteTypeCommand>
{
    public async Task<Result> Handle(DeleteTypeCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.Repository<ProductType, int>();
        var item = await repository.GetByIdAsync(command.Id, ct);
        if (item is null) return Error.NotFound("Type.NotFound", "Type was not found.");
        if (await products.AnyAsync(p => p.TypeId == command.Id, ct))
            return Error.Conflict("Type.InUse", "Products still use this type.");

        repository.Remove(item);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
