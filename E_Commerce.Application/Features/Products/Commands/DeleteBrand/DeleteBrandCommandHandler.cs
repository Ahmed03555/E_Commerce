using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.DeleteBrand;

internal sealed class DeleteBrandCommandHandler(IUnitOfWork unitOfWork, IReadRepository<Product> products)
    : ICommandHandler<DeleteBrandCommand>
{
    public async Task<Result> Handle(DeleteBrandCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.Repository<ProductBrand, int>();
        var item = await repository.GetByIdAsync(command.Id, ct);
        if (item is null) return Error.NotFound("Brand.NotFound", "Brand was not found.");
        if (await products.AnyAsync(p => p.BrandId == command.Id, ct))
            return Error.Conflict("Brand.InUse", "Products still use this brand.");

        repository.Remove(item);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
