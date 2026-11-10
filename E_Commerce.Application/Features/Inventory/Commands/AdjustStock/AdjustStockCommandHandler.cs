using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Features.Products;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Inventory;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Inventory.Commands.AdjustStock;

internal sealed class AdjustStockCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser, TimeProvider clock)
    : ICommandHandler<AdjustStockCommand, int>
{
    public async Task<Result<int>> Handle(AdjustStockCommand command, CancellationToken ct)
    {
        if (command.Quantity == 0) return Error.Validation("Stock.ZeroAdjustment", "Quantity must not be zero.");

        var product = await unitOfWork.Repository<Product, int>().FirstOrDefaultAsync(
            new ProductByIdSpecification(command.ProductId, activeOnly: false, tracking: true), ct);
        if (product is null) return ProductErrors.NotFound(command.ProductId);

        if (!product.AdjustStock(command.Quantity))
            return Error.Validation("Stock.Negative", $"Stock cannot go below zero (current: {product.StockQuantity}).");

        unitOfWork.Repository<StockMovement, long>().Add(new StockMovement
        {
            ProductId = product.Id,
            Quantity = command.Quantity,
            Type = StockMovementType.Adjustment,
            Note = command.Reason,
            CreatedBy = currentUser.Email,
            CreatedAt = clock.GetUtcNow(),
        });

        // Product has a RowVersion → a concurrent checkout makes this fail instead of losing an update.
        await unitOfWork.SaveChangesAsync(ct);
        return product.StockQuantity;
    }
}
