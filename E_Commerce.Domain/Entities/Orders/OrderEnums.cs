namespace E_Commerce.Domain.Entities.Orders;

public enum OrderStatus
{
    Pending = 0,
    PaymentReceived = 1,
    PaymentFailed = 2,
    Processing = 3,
    Shipped = 4,
    Delivered = 5,
    Cancelled = 6,
    Refunded = 7,
}

public enum PaymentMethod
{
    /// <summary>Online card payment via Stripe.</summary>
    Card = 0,

    /// <summary>Cash on delivery.</summary>
    CashOnDelivery = 1,
}
