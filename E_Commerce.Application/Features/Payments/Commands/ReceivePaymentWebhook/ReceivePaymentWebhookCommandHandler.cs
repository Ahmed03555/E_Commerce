using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;
using Microsoft.Extensions.Logging;

namespace E_Commerce.Application.Features.Payments.Commands.ReceivePaymentWebhook;

internal sealed class ReceivePaymentWebhookCommandHandler(
    IPaymentGateway gateway,
    IBackgroundJobService jobs,
    ILogger<ReceivePaymentWebhookCommandHandler> logger)
    : ICommandHandler<ReceivePaymentWebhookCommand>
{
    public Task<Result> Handle(ReceivePaymentWebhookCommand command, CancellationToken ct)
    {
        PaymentWebhookEvent webhook;
        try
        {
            webhook = gateway.ParseWebhookEvent(command.Payload, command.Signature);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Rejected payment webhook (invalid signature or payload)");
            return Task.FromResult(Result.Fail(Error.Validation("Webhook.Invalid", "Invalid webhook signature or payload.")));
        }

        if (webhook.Type == PaymentEventType.Other || webhook.PaymentIntentId is null)
            return Task.FromResult(Result.Ok()); // event we don't care about

        var succeeded = webhook.Type == PaymentEventType.Succeeded;
        jobs.Enqueue<IPaymentEventJob>(job => job.ProcessAsync(
            webhook.PaymentIntentId, succeeded, webhook.AmountInMinorUnits, webhook.FailureReason));

        return Task.FromResult(Result.Ok());
    }
}
