using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.CreateType;

internal sealed class CreateTypeCommandHandler(IUnitOfWork unitOfWork, IReadRepository<ProductType> types)
    : ICommandHandler<CreateTypeCommand, TypeDto>
{
    public async Task<Result<TypeDto>> Handle(CreateTypeCommand command, CancellationToken ct)
    {
        var name = command.Name.Trim();
        if (await types.AnyAsync(t => t.Name == name, ct)) return ProductErrors.DuplicateName(name);

        var type = new ProductType { Name = name };
        unitOfWork.Repository<ProductType, int>().Add(type);
        await unitOfWork.SaveChangesAsync(ct);
        return new TypeDto(type.Id, type.Name);
    }
}
