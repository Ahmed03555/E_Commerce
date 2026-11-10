using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Orders;

/// <summary>
/// Sales order aggregate. Status changes only go through the methods below,
/// so an invalid transition (e.g. Delivered → Pending) is impossible.
/// </summary>
public class Order : AuditableEntity<Guid>
{
    private Order() { } // EF Core

    public Order(
        string buyerEmail,
        ICollection<OrderItem> items,
        int deliveryMethodId,
        decimal shippingPrice,
        OrderAddress shipToAddress,
        decimal subTotal,
        decimal discount,
        string? couponCode,
        PaymentMethod paymentMethod,
        string? paymentIntentId)
    {
        Id = Guid.CreateVersion7(); // time-ordered GUID → less index fragmentation
        BuyerEmail = buyerEmail;
        Items = items;
        DeliveryMethodId = deliveryMethodId;
        ShippingPrice = shippingPrice;
        ShipToAddress = shipToAddress;
        SubTotal = subTotal;
        Discount = discount;
        CouponCode = couponCode;
        PaymentMethod = paymentMethod;
        PaymentIntentId = paymentIntentId;
        OrderDate = DateTimeOffset.UtcNow;
    }

    public string BuyerEmail { get; private set; } = default!;
    public DateTimeOffset OrderDate { get; private set; }
    public ICollection<OrderItem> Items { get; private set; } = [];

    public DeliveryMethod DeliveryMethod { get; private set; } = default!;
    public int DeliveryMethodId { get; private set; }

    public OrderAddress ShipToAddress { get; private set; } = default!;
    public OrderStatus Status { get; private set; } = OrderStatus.Pending;

    public decimal SubTotal { get; private set; }
    public decimal Discount { get; private set; }
    public string? CouponCode { get; private set; }

    /// <summary>Delivery price is copied at checkout so later price changes don't alter old orders.</summary>
    public decimal ShippingPrice { get; private set; }

    public PaymentMethod PaymentMethod { get; private set; }
    public string? PaymentIntentId { get; private set; }
    public string? TrackingNumber { get; private set; }
    public string? CancellationReason { get; private set; }

    public decimal Total => SubTotal - Discount + ShippingPrice;

    // ------------------------- State machine -------------------------

    public Result MarkPaymentReceived()
    {
        if (Status == OrderStatus.PaymentReceived) return Result.Ok(); // idempotent (webhooks retry)
        if (Status is not (OrderStatus.Pending or OrderStatus.PaymentFailed))
            return InvalidTransition(OrderStatus.PaymentReceived);
        Status = OrderStatus.PaymentReceived;
        return Result.Ok();
    }

    public Result MarkPaymentFailed()
    {
        if (Status == OrderStatus.PaymentFailed) return Result.Ok();
        if (Status != OrderStatus.Pending) return InvalidTransition(OrderStatus.PaymentFailed);
        Status = OrderStatus.PaymentFailed;
        return Result.Ok();
    }

    public Result StartProcessing()
    {
        var canProcess = Status == OrderStatus.PaymentReceived
                         || (Status == OrderStatus.Pending && PaymentMethod == PaymentMethod.CashOnDelivery);
        if (!canProcess) return InvalidTransition(OrderStatus.Processing);
        Status = OrderStatus.Processing;
        return Result.Ok();
    }

    public Result Ship(string trackingNumber)
    {
        if (Status != OrderStatus.Processing) return InvalidTransition(OrderStatus.Shipped);
        TrackingNumber = trackingNumber;
        Status = OrderStatus.Shipped;
        return Result.Ok();
    }

    public Result Deliver()
    {
        if (Status != OrderStatus.Shipped) return InvalidTransition(OrderStatus.Delivered);
        Status = OrderStatus.Delivered;
        return Result.Ok();
    }

    public Result Cancel(string? reason)
    {
        if (Status is OrderStatus.Shipped or OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.Refunded)
            return InvalidTransition(OrderStatus.Cancelled);
        CancellationReason = reason;
        Status = OrderStatus.Cancelled;
        return Result.Ok();
    }

    public Result MarkRefunded()
    {
        if (Status is not (OrderStatus.PaymentReceived or OrderStatus.Processing or OrderStatus.Delivered or OrderStatus.Cancelled))
            return InvalidTransition(OrderStatus.Refunded);
        Status = OrderStatus.Refunded;
        return Result.Ok();
    }

    /// <summary>Was money actually collected for this order?</summary>
    public bool IsPaid => Status is OrderStatus.PaymentReceived or OrderStatus.Processing
        or OrderStatus.Shipped or OrderStatus.Delivered;

    private Error InvalidTransition(OrderStatus target) =>
        Error.Conflict("Order.InvalidStatusTransition", $"Cannot change order status from {Status} to {target}.");
}
