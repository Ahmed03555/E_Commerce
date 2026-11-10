using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Inventory;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Commands.CreateProduct;

internal sealed class CreateProductCommandHandler(
    IUnitOfWork unitOfWork,
    IReadRepository<ProductBrand> brands,
    IReadRepository<ProductType> types,
    IReadRepository<Product> products,
    ICurrentUser currentUser,
    TimeProvider clock)
    : ICommandHandler<CreateProductCommand, int>
{
    public async Task<Result<int>> Handle(CreateProductCommand command, CancellationToken ct)
    {
        // Three independent existence checks → run in parallel.
        var brandExists = brands.AnyAsync(b => b.Id == command.BrandId, ct);
        var typeExists = types.AnyAsync(t => t.Id == command.TypeId, ct);
        var skuTaken = string.IsNullOrWhiteSpace(command.Sku)
            ? Task.FromResult(false)
            : products.AnyAsync(p => p.Sku == command.Sku, ct);

        await Task.WhenAll(brandExists, typeExists, skuTaken);

        if (!brandExists.Result) return ProductErrors.BrandNotFound(command.BrandId);
        if (!typeExists.Result) return ProductErrors.TypeNotFound(command.TypeId);
        if (skuTaken.Result) return ProductErrors.DuplicateSku(command.Sku!);

        var product = new Product
        {
            Name = command.Name.Trim(),
            Description = command.Description.Trim(),
            Price = command.Price,
            BrandId = command.BrandId,
            TypeId = command.TypeId,
            Sku = string.IsNullOrWhiteSpace(command.Sku) ? null : command.Sku.Trim(),
            PictureUrl = command.PictureUrl ?? "Images/Products/placeholder.png",
            ReorderLevel = command.ReorderLevel,
        };
        product.SetInitialStock(command.InitialStock);

        unitOfWork.Repository<Product, int>().Add(product);
        await unitOfWork.SaveChangesAsync(ct); // generates product.Id

        if (command.InitialStock > 0)
        {
            unitOfWork.Repository<StockMovement, long>().Add(new StockMovement
            {
                ProductId = product.Id,
                Quantity = command.InitialStock,
                Type = StockMovementType.InitialStock,
                CreatedBy = currentUser.Email,
                CreatedAt = clock.GetUtcNow(),
            });
            await unitOfWork.SaveChangesAsync(ct);
        }

        return product.Id;
    }
}
