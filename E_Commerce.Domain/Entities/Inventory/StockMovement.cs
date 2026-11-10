using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Inventory;

/// <summary>
/// Inventory ledger: every stock change (sale, purchase receipt, manual adjustment,
/// cancellation, return) is recorded so stock history is fully traceable.
/// </summary>
public class StockMovement : BaseEntity<long>
{
    public int ProductId { get; set; }

    /// <summary>Positive = stock in, negative = stock out.</summary>
    public int Quantity { get; set; }

    public StockMovementType Type { get; set; }

    /// <summary>Order id, purchase order id, ... depending on <see cref="Type"/>.</summary>
    public string? Reference { get; set; }

    public string? Note { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public enum StockMovementType
{
    InitialStock = 0,
    Sale = 1,
    PurchaseReceipt = 2,
    Adjustment = 3,
    OrderCancellation = 4,
    CustomerReturn = 5,
}
