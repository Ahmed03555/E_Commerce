using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Inventory;
using E_Commerce.Domain.Entities.Purchasing;

namespace E_Commerce.Application.Features.PurchaseOrders.Commands.ChangePurchaseOrderStatus;

internal sealed class ChangePurchaseOrderStatusCommandHandler(
    IUnitOfWork unitOfWork,
    IInventoryService inventory,
    ICurrentUser currentUser,
    TimeProvider clock)
    : ICommandHandler<ChangePurchaseOrderStatusCommand>
{
    public async Task<Result> Handle(ChangePurchaseOrderStatusCommand command, CancellationToken ct)
    {
        var purchaseOrder = await unitOfWork.Repository<PurchaseOrder, int>().FirstOrDefaultAsync(
            new PurchaseOrderByIdSpecification(command.Id, tracking: true, includeItems: command.Action == PurchaseOrderAction.Receive), ct);
        if (purchaseOrder is null) return PurchaseOrderErrors.NotFound(command.Id);

        switch (command.Action)
        {
            case PurchaseOrderAction.Submit:
                return await SaveIfOk(purchaseOrder.MarkOrdered(), ct);

            case PurchaseOrderAction.Cancel:
                return await SaveIfOk(purchaseOrder.Cancel(), ct);

            case PurchaseOrderAction.Receive:
                var now = clock.GetUtcNow();
                var received = purchaseOrder.MarkReceived(now);
                if (received.IsFailure) return received;

                // Stock + ledger + status in ONE transaction.
                return await unitOfWork.ExecuteInTransactionAsync(async tct =>
                {
                    foreach (var line in purchaseOrder.Items.OrderBy(i => i.ProductId))
                    {
                        await inventory.IncreaseStockAsync(line.ProductId, line.Quantity, tct);
                        unitOfWork.Repository<StockMovement, long>().Add(new StockMovement
                        {
                            ProductId = line.ProductId,
                            Quantity = line.Quantity,
                            Type = StockMovementType.PurchaseReceipt,
                            Reference = $"PO:{purchaseOrder.Id}",
                            CreatedBy = currentUser.Email,
                            CreatedAt = now,
                        });
                    }

                    await unitOfWork.SaveChangesAsync(tct);
                    return Result.Ok();
                }, ct);

            default:
                return Error.Validation("PurchaseOrder.InvalidAction", "Unknown action.");
        }
    }

    private async Task<Result> SaveIfOk(Result result, CancellationToken ct)
    {
        if (result.IsSuccess) await unitOfWork.SaveChangesAsync(ct);
        return result;
    }
}
