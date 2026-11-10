using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Payments.Commands.ProcessPaymentEvent;
using E_Commerce.Domain.Common;
using Microsoft.Extensions.Logging;

namespace E_Commerce.Infrastructure.BackgroundJobs;

/// <summary>
/// Processes Stripe webhooks outside the HTTP request (the webhook endpoint answers 200 at once).
/// If the order doesn't exist yet (webhook arrived first) the job throws → Hangfire retries it later
/// (default policy: 10 attempts with exponential back-off).
/// </summary>
internal sealed class PaymentEventJob(ISender sender, ILogger<PaymentEventJob> logger) : IPaymentEventJob
{
    public async Task ProcessAsync(string paymentIntentId, bool succeeded, long amountInMinorUnits, string? failureReason)
    {
        var result = await sender.Send(new ProcessPaymentEventCommand(paymentIntentId, succeeded, amountInMinorUnits, failureReason));
        if (result.IsSuccess) return;

        if (result.FirstError.ErrorType == ErrorType.NotFound)
            throw new InvalidOperationException(result.FirstError.Description); // → retry

        logger.LogWarning("Payment event for {PaymentIntentId} ignored: {Error}", paymentIntentId, result.FirstError.Description);
    }
}
