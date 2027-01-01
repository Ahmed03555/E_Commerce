using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Orders;

internal static class OrderErrors
{
    public static Error NotFound(Guid id) => Error.NotFound("Order.NotFound", $"Order {id} was not found.");
    public static Error DeliveryMethodNotFound(int id) => Error.NotFound("DeliveryMethod.NotFound", $"Delivery method {id} was not found.");
    public static Error ProductUnavailable(int id) => Error.NotFound("Product.Unavailable", $"Product {id} is no longer available.");
    public static Error OutOfStock(string name) => Error.Conflict("Product.OutOfStock", $"Not enough stock for '{name}'.");
    public static Error InvalidCoupon(string code) => Error.Validation("Coupon.Invalid", $"Coupon '{code}' is not valid.");

    public static readonly Error PaymentIntentRequired = Error.Validation(
        "Order.PaymentIntentRequired",
        "Create the payment intent first: POST /api/payments/{basketId}.");

    public static readonly Error CheckoutInProgress = Error.Conflict(
        "Order.CheckoutInProgress", "This basket is already being checked out. Try again in a moment.");
    public static readonly Error PaymentIntentInUse = Error.Conflict(
        "Order.PaymentIntentInUse", "This payment is already linked to another order.");
    public static readonly Error NotRefundable = Error.Conflict(
        "Order.NotRefundable", "Only orders paid online by card can be refunded.");
}
