using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Orders.Services;
using E_Commerce.Application.Features.Orders.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Entities.Payments;
using Microsoft.Extensions.Logging;

namespace E_Commerce.Application.Features.Payments.Commands.ProcessPaymentEvent;

internal sealed class ProcessPaymentEventCommandHandler(
    IUnitOfWork unitOfWork,
    OrderPaymentRecorder payments,
    IBackgroundJobService jobs,
    ILogger<ProcessPaymentEventCommandHandler> logger)
    : ICommandHandler<ProcessPaymentEventCommand>
{
    public async Task<Result> Handle(ProcessPaymentEventCommand command, CancellationToken ct)
    {
        var order = await unitOfWork.Repository<Order, Guid>()
            .FirstOrDefaultAsync(new OrderByPaymentIntentSpecification(command.PaymentIntentId, tracking: true), ct);

        // The webhook can arrive BEFORE the order is created → NotFound makes the job retry later.
        if (order is null)
            return Error.NotFound("Order.NotFoundForPayment", $"No order for payment intent {command.PaymentIntentId} yet.");

        if (command.Succeeded)
        {
            if (order.Status == OrderStatus.PaymentReceived) return Result.Ok(); // duplicate webhook

            // The client pays BEFORE the order exists, so the basket may have changed after the charge.
            // Never mark an order paid unless the money matches; keep it Pending for manual review.
            if (Money.ToMinorUnits(order.Total) != command.AmountInMinorUnits)
            {
                logger.LogError("PAYMENT MISMATCH: paid {Paid}, order total {Total}, order {OrderId}. Review / refund manually.",
                    command.AmountInMinorUnits, Money.ToMinorUnits(order.Total), order.Id);
                payments.RecordTransaction(order, PaymentStatus.Failed, command.PaymentIntentId,
                    $"Amount mismatch: paid {command.AmountInMinorUnits} minor units.");
                await unitOfWork.SaveChangesAsync(ct);
                return Result.Ok(); // retrying can't fix it
            }

            var marked = order.MarkPaymentReceived();
            if (marked.IsFailure)
            {
                // e.g. the order was cancelled meanwhile: the money was taken, a human must see it.
                logger.LogError("Payment succeeded for order {OrderId} in status {Status}. Refund may be needed.",
                    order.Id, order.Status);
                return marked;
            }
            payments.RecordTransaction(order, PaymentStatus.Succeeded, command.PaymentIntentId);
            await payments.EnsureInvoiceAsync(order, ct);
        }
        else
        {
            if (order.Status == OrderStatus.PaymentFailed) return Result.Ok();

            var marked = order.MarkPaymentFailed();
            if (marked.IsFailure) return marked;

            payments.RecordTransaction(order, PaymentStatus.Failed, command.PaymentIntentId, command.FailureReason);
        }

        await unitOfWork.SaveChangesAsync(ct);
        jobs.Enqueue<IOrderNotificationJob>(job => job.SendOrderStatusChangedAsync(order.Id));
        return Result.Ok();
    }
}
