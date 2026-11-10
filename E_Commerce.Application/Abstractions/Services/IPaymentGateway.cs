namespace E_Commerce.Application.Abstractions.Services;

public sealed record PaymentIntentResult(string PaymentIntentId, string ClientSecret);

public sealed record RefundResult(string RefundId, string Status);

public enum PaymentEventType
{
    Other = 0,
    Succeeded = 1,
    Failed = 2,
}

/// <summary>Provider-agnostic, already signature-verified webhook event.</summary>
public sealed record PaymentWebhookEvent(
    string EventId,
    PaymentEventType Type,
    string? PaymentIntentId,
    long AmountInMinorUnits,
    string? FailureReason);

/// <summary>Abstraction over Stripe (or any provider). All calls have a timeout.</summary>
public interface IPaymentGateway
{
    Task<PaymentIntentResult> CreatePaymentIntentAsync(
        long amountInMinorUnits, string currency, IDictionary<string, string>? metadata, CancellationToken ct = default);

    Task<PaymentIntentResult> UpdatePaymentIntentAsync(
        string paymentIntentId, long amountInMinorUnits, CancellationToken ct = default);

    Task<RefundResult> RefundAsync(string paymentIntentId, long? amountInMinorUnits, CancellationToken ct = default);

    /// <summary>Verifies the webhook signature. Throws if the payload is not authentic.</summary>
    PaymentWebhookEvent ParseWebhookEvent(string json, string signatureHeader);
}
