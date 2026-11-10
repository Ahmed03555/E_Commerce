using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.CreateBrand;

internal sealed class CreateBrandCommandHandler(IUnitOfWork unitOfWork, IReadRepository<ProductBrand> brands)
    : ICommandHandler<CreateBrandCommand, BrandDto>
{
    public async Task<Result<BrandDto>> Handle(CreateBrandCommand command, CancellationToken ct)
    {
        var name = command.Name.Trim();
        if (await brands.AnyAsync(b => b.Name == name, ct)) return ProductErrors.DuplicateName(name);

        var brand = new ProductBrand { Name = name };
        unitOfWork.Repository<ProductBrand, int>().Add(brand);
        await unitOfWork.SaveChangesAsync(ct);
        return new BrandDto(brand.Id, brand.Name);
    }
}
