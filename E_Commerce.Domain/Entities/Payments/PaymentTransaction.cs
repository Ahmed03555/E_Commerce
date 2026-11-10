using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Payments;

/// <summary>Payment ledger: one row per payment event (succeeded, failed, refunded).</summary>
public class PaymentTransaction : BaseEntity<long>
{
    public Guid OrderId { get; set; }
    public string Provider { get; set; } = "Stripe";
    public string? ProviderReference { get; set; } // PaymentIntent id / refund id
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public PaymentStatus Status { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public enum PaymentStatus
{
    Succeeded = 0,
    Failed = 1,
    Refunded = 2,
    CashCollected = 3,
}
