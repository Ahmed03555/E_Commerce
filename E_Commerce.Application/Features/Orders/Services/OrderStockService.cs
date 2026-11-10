using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Inventory;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Services;

/// <summary>
/// Reserves / releases stock for orders and writes the inventory ledger (StockMovements).
/// Must be called inside IUnitOfWork.ExecuteInTransactionAsync.
/// </summary>
internal sealed class OrderStockService(
    IUnitOfWork unitOfWork,
    IInventoryService inventory,
    ICurrentUser currentUser,
    TimeProvider clock)
{
    public async Task<Result> ReserveAsync(IEnumerable<PricedLine> lines, Guid orderId, CancellationToken ct)
    {
        // Always lock rows in the same order (by product id) → no deadlocks between parallel checkouts.
        foreach (var line in lines.OrderBy(l => l.ProductId))
        {
            if (!await inventory.TryDecreaseStockAsync(line.ProductId, line.Quantity, ct))
                return Error.Conflict("Product.OutOfStock", $"Not enough stock for '{line.Name}'.");

            AddMovement(line.ProductId, -line.Quantity, StockMovementType.Sale, orderId);
        }

        return Result.Ok();
    }

    public async Task ReleaseAsync(Order order, StockMovementType reason, CancellationToken ct)
    {
        foreach (var item in order.Items.OrderBy(i => i.ItemOrdered.ProductId))
        {
            await inventory.IncreaseStockAsync(item.ItemOrdered.ProductId, item.Quantity, ct);
            AddMovement(item.ItemOrdered.ProductId, item.Quantity, reason, order.Id);
        }
    }

    private void AddMovement(int productId, int quantity, StockMovementType type, Guid orderId) =>
        unitOfWork.Repository<StockMovement, long>().Add(new StockMovement
        {
            ProductId = productId,
            Quantity = quantity,
            Type = type,
            Reference = $"Order:{orderId}",
            CreatedBy = currentUser.Email ?? "system",
            CreatedAt = clock.GetUtcNow(),
        });
}
