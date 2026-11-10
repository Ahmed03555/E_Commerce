using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Orders.Services;
using E_Commerce.Application.Features.Orders.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Inventory;
using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Entities.Payments;

namespace E_Commerce.Application.Features.Orders.Commands.RefundOrder;

internal sealed class RefundOrderCommandHandler(
    IUnitOfWork unitOfWork,
    IPaymentGateway gateway,
    OrderStockService stock,
    OrderPaymentRecorder payments,
    IBackgroundJobService jobs)
    : ICommandHandler<RefundOrderCommand>
{
    public async Task<Result> Handle(RefundOrderCommand command, CancellationToken ct)
    {
        var order = await unitOfWork.Repository<Order, Guid>().FirstOrDefaultAsync(
            new OrderByIdSpecification(command.OrderId, null, tracking: true, includeItems: true), ct);
        if (order is null) return OrderErrors.NotFound(command.OrderId);

        if (order.PaymentMethod != PaymentMethod.Card || order.PaymentIntentId is null || !order.IsPaid)
            return OrderErrors.NotRefundable;

        var wasDelivered = order.Status is OrderStatus.Shipped or OrderStatus.Delivered;
        var refunded = order.MarkRefunded();
        if (refunded.IsFailure) return refunded;

        var refund = await gateway.RefundAsync(order.PaymentIntentId, Money.ToMinorUnits(order.Total), ct);

        var result = await unitOfWork.ExecuteInTransactionAsync(async tct =>
        {
            // Not shipped yet → items are still in the warehouse. Delivered → only if they were returned.
            if (!wasDelivered)
                await stock.ReleaseAsync(order, StockMovementType.OrderCancellation, tct);
            else if (command.RestockReturnedItems)
                await stock.ReleaseAsync(order, StockMovementType.CustomerReturn, tct);

            payments.RecordTransaction(order, PaymentStatus.Refunded, refund.RefundId, command.Reason);
            await payments.MarkInvoiceRefundedAsync(order.Id, tct);
            await unitOfWork.SaveChangesAsync(tct);
            return Result.Ok();
        }, ct);

        if (result.IsSuccess)
            jobs.Enqueue<IOrderNotificationJob>(job => job.SendOrderStatusChangedAsync(order.Id));

        return result;
    }
}
