using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Tests.Domain;

public class OrderTests
{
    private static Order NewOrder(PaymentMethod method = PaymentMethod.Card) => new(
        buyerEmail: "buyer@test.com",
        items: [new OrderItem { ItemOrdered = new ProductItemOrdered { ProductId = 1, ProductName = "Shirt", PictureUrl = "x.jpg" }, Price = 50, Quantity = 2 }],
        deliveryMethodId: 1,
        shippingPrice: 10,
        shipToAddress: new OrderAddress { FirstName = "A", LastName = "Y", Street = "S", City = "Cairo", Country = "EG" },
        subTotal: 100,
        discount: 15,
        couponCode: "SAVE",
        paymentMethod: method,
        paymentIntentId: method == PaymentMethod.Card ? "pi_123" : null);

    [Fact]
    public void Total_is_subtotal_minus_discount_plus_shipping()
    {
        Assert.Equal(95m, NewOrder().Total);
    }

    [Fact]
    public void New_order_is_pending_and_has_a_version7_guid()
    {
        var order = NewOrder();
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(7, order.Id.Version);
    }

    [Fact]
    public void Card_order_follows_the_happy_path()
    {
        var order = NewOrder();
        Assert.True(order.MarkPaymentReceived().IsSuccess);
        Assert.True(order.StartProcessing().IsSuccess);
        Assert.True(order.Ship("TRACK-1").IsSuccess);
        Assert.True(order.Deliver().IsSuccess);
        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Equal("TRACK-1", order.TrackingNumber);
    }

    [Fact]
    public void Payment_received_is_idempotent_for_duplicate_webhooks()
    {
        var order = NewOrder();
        Assert.True(order.MarkPaymentReceived().IsSuccess);
        Assert.True(order.MarkPaymentReceived().IsSuccess);
        Assert.Equal(OrderStatus.PaymentReceived, order.Status);
    }

    [Fact]
    public void Unpaid_card_order_cannot_start_processing()
    {
        var result = NewOrder().StartProcessing();
        Assert.True(result.IsFailure);
        Assert.Equal("Order.InvalidStatusTransition", result.FirstError.Code);
    }

    [Fact]
    public void Cash_on_delivery_order_can_be_processed_without_payment()
    {
        Assert.True(NewOrder(PaymentMethod.CashOnDelivery).StartProcessing().IsSuccess);
    }

    [Fact]
    public void Shipped_order_cannot_be_cancelled()
    {
        var order = NewOrder(PaymentMethod.CashOnDelivery);
        order.StartProcessing();
        order.Ship("T");
        Assert.True(order.Cancel("changed my mind").IsFailure);
    }

    [Fact]
    public void Paid_order_can_be_cancelled_then_refunded()
    {
        var order = NewOrder();
        order.MarkPaymentReceived();
        Assert.True(order.IsPaid);
        Assert.True(order.Cancel(null).IsSuccess);
        Assert.True(order.MarkRefunded().IsSuccess);
        Assert.Equal(OrderStatus.Refunded, order.Status);
    }
}
