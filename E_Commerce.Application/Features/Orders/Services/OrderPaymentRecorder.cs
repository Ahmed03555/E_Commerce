using E_Commerce.Application.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Invoices;
using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Entities.Payments;
using Microsoft.Extensions.Options;

namespace E_Commerce.Application.Features.Orders.Services;

/// <summary>Writes payment-ledger rows and invoices (shared by payments, delivery and refunds).</summary>
internal sealed class OrderPaymentRecorder(IUnitOfWork unitOfWork, IOptions<PaymentSettings> settings, TimeProvider clock)
{
    public void RecordTransaction(Order order, PaymentStatus status, string? providerReference, string? failureReason = null) =>
        unitOfWork.Repository<PaymentTransaction, long>().Add(new PaymentTransaction
        {
            OrderId = order.Id,
            Provider = order.PaymentMethod == PaymentMethod.Card ? "Stripe" : "Cash",
            ProviderReference = providerReference,
            Amount = order.Total,
            Currency = settings.Value.DefaultCurrency.ToUpperInvariant(),
            Status = status,
            FailureReason = failureReason,
            CreatedAt = clock.GetUtcNow(),
        });

    /// <summary>Creates the invoice once (idempotent: webhooks can be delivered more than once).</summary>
    public async Task EnsureInvoiceAsync(Order order, CancellationToken ct)
    {
        var invoices = unitOfWork.Repository<Invoice, int>();
        if (await invoices.AnyAsync(i => i.OrderId == order.Id, ct)) return;

        var now = clock.GetUtcNow();
        invoices.Add(new Invoice
        {
            InvoiceNumber = Invoice.GenerateNumber(now, order.Id),
            OrderId = order.Id,
            CustomerEmail = order.BuyerEmail,
            SubTotal = order.SubTotal,
            Discount = order.Discount,
            Shipping = order.ShippingPrice,
            Total = order.Total,
            Status = InvoiceStatus.Paid,
            IssuedAt = now,
        });
    }

    public async Task MarkInvoiceRefundedAsync(Guid orderId, CancellationToken ct)
    {
        var invoice = await unitOfWork.Repository<Invoice, int>()
            .FirstOrDefaultAsync(new Invoices.Specifications.InvoiceByOrderSpecification(orderId, tracking: true), ct);
        if (invoice is not null) invoice.Status = InvoiceStatus.Refunded;
    }
}
