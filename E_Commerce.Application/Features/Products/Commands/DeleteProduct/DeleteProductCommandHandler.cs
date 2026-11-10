using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.DeleteProduct;

internal sealed class DeleteProductCommandHandler(IUnitOfWork unitOfWork, TimeProvider clock)
    : ICommandHandler<DeleteProductCommand>
{
    public async Task<Result> Handle(DeleteProductCommand command, CancellationToken ct)
    {
        var product = await unitOfWork.Repository<Product, int>().FirstOrDefaultAsync(
            new ProductByIdSpecification(command.Id, activeOnly: false, tracking: true), ct);
        if (product is null) return ProductErrors.NotFound(command.Id);

        product.SoftDelete(clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
