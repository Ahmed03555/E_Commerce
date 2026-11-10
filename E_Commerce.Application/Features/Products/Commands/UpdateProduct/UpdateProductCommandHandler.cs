using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.UpdateProduct;

internal sealed class UpdateProductCommandHandler(
    IUnitOfWork unitOfWork,
    IReadRepository<ProductBrand> brands,
    IReadRepository<ProductType> types,
    IReadRepository<Product> products)
    : ICommandHandler<UpdateProductCommand>
{
    public async Task<Result> Handle(UpdateProductCommand command, CancellationToken ct)
    {
        var repository = unitOfWork.Repository<Product, int>();
        var product = await repository.FirstOrDefaultAsync(
            new ProductByIdSpecification(command.Id, activeOnly: false, tracking: true), ct);
        if (product is null) return ProductErrors.NotFound(command.Id);

        var brandExists = brands.AnyAsync(b => b.Id == command.BrandId, ct);
        var typeExists = types.AnyAsync(t => t.Id == command.TypeId, ct);
        var sku = string.IsNullOrWhiteSpace(command.Sku) ? null : command.Sku.Trim();
        var skuTaken = sku is null
            ? Task.FromResult(false)
            : products.AnyAsync(p => p.Sku == sku && p.Id != command.Id, ct);

        await Task.WhenAll(brandExists, typeExists, skuTaken);

        if (!brandExists.Result) return ProductErrors.BrandNotFound(command.BrandId);
        if (!typeExists.Result) return ProductErrors.TypeNotFound(command.TypeId);
        if (skuTaken.Result) return ProductErrors.DuplicateSku(sku!);

        product.Name = command.Name.Trim();
        product.Description = command.Description.Trim();
        product.Price = command.Price;
        product.BrandId = command.BrandId;
        product.TypeId = command.TypeId;
        product.Sku = sku;
        product.ReorderLevel = command.ReorderLevel;
        product.IsActive = command.IsActive;

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
