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

namespace E_Commerce.Application.Features.Orders.Commands.CancelOrder;

internal sealed class CancelOrderCommandHandler(
    IUnitOfWork unitOfWork,
    OrderStockService stock,
    OrderPaymentRecorder payments,
    IPaymentGateway gateway,
    IBackgroundJobService jobs,
    ICurrentUser currentUser)
    : ICommandHandler<CancelOrderCommand>
{
    public async Task<Result> Handle(CancelOrderCommand command, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var order = await unitOfWork.Repository<Order, Guid>().FirstOrDefaultAsync(
            new OrderByIdSpecification(command.OrderId, currentUser.IsAdmin ? null : email, tracking: true, includeItems: true), ct);
        if (order is null) return OrderErrors.NotFound(command.OrderId);

        var mustRefund = order.IsPaid && order.PaymentMethod == PaymentMethod.Card && order.PaymentIntentId is not null;

        var cancelled = order.Cancel(command.Reason);
        if (cancelled.IsFailure) return cancelled;

        // External call (has its own timeout) BEFORE touching the DB: if Stripe fails, nothing changes.
        string? refundId = null;
        if (mustRefund)
            refundId = (await gateway.RefundAsync(order.PaymentIntentId!, Money.ToMinorUnits(order.Total), ct)).RefundId;

        var result = await unitOfWork.ExecuteInTransactionAsync(async tct =>
        {
            await stock.ReleaseAsync(order, StockMovementType.OrderCancellation, tct);

            if (mustRefund)
            {
                order.MarkRefunded();
                payments.RecordTransaction(order, PaymentStatus.Refunded, refundId);
                await payments.MarkInvoiceRefundedAsync(order.Id, tct);
            }

            await unitOfWork.SaveChangesAsync(tct);
            return Result.Ok();
        }, ct);

        if (result.IsSuccess)
            jobs.Enqueue<IOrderNotificationJob>(job => job.SendOrderStatusChangedAsync(order.Id));

        return result;
    }
}
