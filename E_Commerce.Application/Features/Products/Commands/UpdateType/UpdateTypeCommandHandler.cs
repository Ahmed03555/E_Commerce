using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Products;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.UpdateType;

internal sealed class UpdateTypeCommandHandler(IUnitOfWork unitOfWork, IReadRepository<ProductType> existing)
    : ICommandHandler<UpdateTypeCommand, TypeDto>
{
    public async Task<Result<TypeDto>> Handle(UpdateTypeCommand command, CancellationToken ct)
    {
        var name = command.Name.Trim();
        var repository = unitOfWork.Repository<ProductType, int>();
        var item = await repository.GetByIdAsync(command.Id, ct);
        if (item is null) return Error.NotFound("Type.NotFound", "Type was not found.");
        if (await existing.AnyAsync(x => x.Name == name && x.Id != command.Id, ct))
            return ProductErrors.DuplicateName(name);

        item.Name = name;
        repository.Update(item);
        await unitOfWork.SaveChangesAsync(ct);
        return new TypeDto(item.Id, item.Name);
    }
}
