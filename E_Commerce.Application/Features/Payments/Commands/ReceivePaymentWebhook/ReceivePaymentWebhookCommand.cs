using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Payments.Commands.ReceivePaymentWebhook;

/// <summary>
/// Stripe webhook entry point: verify the signature, then hand the event to the background
/// queue and answer 200 immediately (Stripe expects a fast response).
/// </summary>
public sealed record ReceivePaymentWebhookCommand(string Payload, string Signature) : ICommand;
