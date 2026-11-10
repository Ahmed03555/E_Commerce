using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Purchasing;

/// <summary>
/// Purchase order sent to a supplier. Receiving it increases product stock
/// (see ReceivePurchaseOrderCommandHandler).
/// </summary>
public class PurchaseOrder : AuditableEntity<int>
{
    public int SupplierId { get; set; }
    public Supplier Supplier { get; set; } = default!;

    public PurchaseOrderStatus Status { get; private set; } = PurchaseOrderStatus.Draft;
    public DateTimeOffset? ExpectedDeliveryDate { get; set; }
    public DateTimeOffset? ReceivedAt { get; private set; }
    public string? Notes { get; set; }

    public ICollection<PurchaseOrderItem> Items { get; set; } = [];

    public decimal TotalCost => Items.Sum(i => i.UnitCost * i.Quantity);

    public Result MarkOrdered()
    {
        if (Status != PurchaseOrderStatus.Draft)
            return Error.Conflict("PurchaseOrder.InvalidStatus", "Only draft purchase orders can be sent to the supplier.");
        Status = PurchaseOrderStatus.Ordered;
        return Result.Ok();
    }

    public Result MarkReceived(DateTimeOffset now)
    {
        if (Status is PurchaseOrderStatus.Received or PurchaseOrderStatus.Cancelled)
            return Error.Conflict("PurchaseOrder.InvalidStatus", $"Purchase order is already {Status}.");
        Status = PurchaseOrderStatus.Received;
        ReceivedAt = now;
        return Result.Ok();
    }

    public Result Cancel()
    {
        if (Status == PurchaseOrderStatus.Received)
            return Error.Conflict("PurchaseOrder.InvalidStatus", "A received purchase order cannot be cancelled.");
        Status = PurchaseOrderStatus.Cancelled;
        return Result.Ok();
    }
}

public class PurchaseOrderItem : BaseEntity<int>
{
    public int PurchaseOrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = default!;
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
}

public enum PurchaseOrderStatus
{
    Draft = 0,
    Ordered = 1,
    Received = 2,
    Cancelled = 3,
}
