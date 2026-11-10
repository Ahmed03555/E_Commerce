using System.Net;
using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Features.Orders;
using E_Commerce.Application.Features.Orders.Specifications;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Infrastructure.BackgroundJobs;

/// <summary>Order e-mails (SMTP is slow → never done inside the checkout request).</summary>
internal sealed class OrderNotificationJob(IReadRepository<Order> orders, IEmailSender email) : IOrderNotificationJob
{
    public async Task SendOrderConfirmationAsync(Guid orderId)
    {
        var order = await LoadAsync(orderId);
        if (order is null) return;

        await email.SendAsync(order.BuyerEmail, $"Order confirmed #{ShortId(order.Id)}",
            $"""
             <h2>Thank you for your order!</h2>
             <p>Order <b>#{ShortId(order.Id)}</b> — {order.ItemsCount} item(s), total <b>{order.Total:0.00}</b>.</p>
             <p>Payment: {order.PaymentMethod}. We will e-mail you again when it ships.</p>
             """);
    }

    public async Task SendOrderStatusChangedAsync(Guid orderId)
    {
        var order = await LoadAsync(orderId);
        if (order is null) return;

        await email.SendAsync(order.BuyerEmail, $"Order #{ShortId(order.Id)} is now {order.Status}",
            $"<p>Your order <b>#{ShortId(order.Id)}</b> status changed to <b>{WebUtility.HtmlEncode(order.Status.ToString())}</b>.</p>");
    }

    private async Task<OrderSummaryDto?> LoadAsync(Guid orderId) =>
        await orders.FirstOrDefaultAsync(new OrderByIdSpecification(orderId, null), OrderProjections.ToSummary);

    private static string ShortId(Guid id) => id.ToString("N")[^8..].ToUpperInvariant();
}
