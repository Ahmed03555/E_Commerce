using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Payments.Commands.ProcessPaymentEvent;

/// <summary>
/// Applies a verified Stripe webhook (sent from the background job, not from the HTTP request).
/// Idempotent: processing the same event twice has no extra effect.
/// </summary>
public sealed record ProcessPaymentEventCommand(
    string PaymentIntentId,
    bool Succeeded,
    long AmountInMinorUnits,
    string? FailureReason) : ICommand;
