using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Features.Orders.Services;
using E_Commerce.Application.Features.Orders.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Entities.Payments;

namespace E_Commerce.Application.Features.Orders.Commands.UpdateOrderStatus;

internal sealed class UpdateOrderStatusCommandHandler(
    IUnitOfWork unitOfWork,
    OrderPaymentRecorder payments,
    IBackgroundJobService jobs)
    : ICommandHandler<UpdateOrderStatusCommand>
{
    public async Task<Result> Handle(UpdateOrderStatusCommand command, CancellationToken ct)
    {
        var order = await unitOfWork.Repository<Order, Guid>()
            .FirstOrDefaultAsync(new OrderByIdSpecification(command.OrderId, null, tracking: true), ct);
        if (order is null) return OrderErrors.NotFound(command.OrderId);

        Result result = command.Action switch
        {
            OrderStatusAction.StartProcessing => order.StartProcessing(),
            OrderStatusAction.Ship when string.IsNullOrWhiteSpace(command.TrackingNumber) =>
                Error.Validation("Order.TrackingNumberRequired", "A tracking number is required to ship an order."),
            OrderStatusAction.Ship => order.Ship(command.TrackingNumber!.Trim()),
            OrderStatusAction.Deliver => order.Deliver(),
            _ => Error.Validation("Order.InvalidAction", "Unknown action."),
        };
        if (result.IsFailure) return result;

        // Cash on delivery: money is collected at delivery → record payment + issue invoice.
        if (command.Action == OrderStatusAction.Deliver && order.PaymentMethod == PaymentMethod.CashOnDelivery)
        {
            payments.RecordTransaction(order, PaymentStatus.CashCollected, providerReference: null);
            await payments.EnsureInvoiceAsync(order, ct);
        }

        await unitOfWork.SaveChangesAsync(ct);
        jobs.Enqueue<IOrderNotificationJob>(job => job.SendOrderStatusChangedAsync(order.Id));
        return Result.Ok();
    }
}
