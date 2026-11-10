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

            if (Money.ToMinorUnits(order.Total) != command.AmountInMinorUnits)
                logger.LogWarning("Paid amount {Paid} differs from order total {Total} for order {OrderId}",
                    command.AmountInMinorUnits, Money.ToMinorUnits(order.Total), order.Id);

            var marked = order.MarkPaymentReceived();
            if (marked.IsFailure) return marked;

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
