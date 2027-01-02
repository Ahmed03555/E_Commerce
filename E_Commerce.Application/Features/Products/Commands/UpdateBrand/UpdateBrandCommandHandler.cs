using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Products;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.UpdateBrand;

internal sealed class UpdateBrandCommandHandler(IUnitOfWork unitOfWork, IReadRepository<ProductBrand> existing)
    : ICommandHandler<UpdateBrandCommand, BrandDto>
{
    public async Task<Result<BrandDto>> Handle(UpdateBrandCommand command, CancellationToken ct)
    {
        var name = command.Name.Trim();
        var repository = unitOfWork.Repository<ProductBrand, int>();
        var item = await repository.GetByIdAsync(command.Id, ct);
        if (item is null) return Error.NotFound("Brand.NotFound", "Brand was not found.");
        if (await existing.AnyAsync(x => x.Name == name && x.Id != command.Id, ct))
            return ProductErrors.DuplicateName(name);

        item.Name = name;
        repository.Update(item);
        await unitOfWork.SaveChangesAsync(ct);
        return new BrandDto(item.Id, item.Name);
    }
}
