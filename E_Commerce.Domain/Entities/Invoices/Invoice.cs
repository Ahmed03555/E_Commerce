using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Invoices;

/// <summary>Sales invoice generated once an order is paid (or delivered for cash on delivery).</summary>
public class Invoice : BaseEntity<int>
{
    public string InvoiceNumber { get; set; } = default!;
    public Guid OrderId { get; set; }
    public string CustomerEmail { get; set; } = default!;
    public decimal SubTotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Shipping { get; set; }
    public decimal Total { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Paid;
    public DateTimeOffset IssuedAt { get; set; }

    /// <summary>INV-20261110-3F2A9C (date + short unique suffix).</summary>
    public static string GenerateNumber(DateTimeOffset now, Guid orderId)
        => $"INV-{now:yyyyMMdd}-{orderId.ToString("N")[^6..].ToUpperInvariant()}";
}

public enum InvoiceStatus
{
    Paid = 0,
    Refunded = 1,
}
