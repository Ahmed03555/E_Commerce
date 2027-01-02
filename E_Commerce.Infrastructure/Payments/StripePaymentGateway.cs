using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using Microsoft.Extensions.Options;
using Stripe;

namespace E_Commerce.Infrastructure.Payments;

/// <summary>
/// Stripe implementation. Uses an HttpClient from IHttpClientFactory (connection pooling +
/// a hard TIMEOUT from "Stripe:TimeoutSeconds") and Stripe's own safe retries
/// (idempotency keys are added automatically, so a retried POST never charges twice).
/// </summary>
internal sealed class StripePaymentGateway(IHttpClientFactory httpClientFactory, IOptions<PaymentSettings> options)
    : IPaymentGateway
{
    public const string HttpClientName = "stripe";

    private readonly PaymentSettings _settings = options.Value;
    private IStripeClient? _client;

    private IStripeClient Client => _client ??= new StripeClient(
        apiKey: string.IsNullOrWhiteSpace(_settings.SecretKey)
            ? throw new InvalidOperationException("Stripe:SecretKey is not configured.")
            : _settings.SecretKey,
        httpClient: new SystemNetHttpClient(httpClient: httpClientFactory.CreateClient(HttpClientName), maxNetworkRetries: 2));

    public async Task<PaymentIntentResult> CreatePaymentIntentAsync(
        long amountInMinorUnits, string currency, IDictionary<string, string>? metadata, CancellationToken ct = default)
    {
        var intent = await new PaymentIntentService(Client).CreateAsync(new PaymentIntentCreateOptions
        {
            Amount = amountInMinorUnits,
            Currency = currency.ToLowerInvariant(),
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true },
            Metadata = metadata is null ? null : new Dictionary<string, string>(metadata),
        }, cancellationToken: ct);

        return new PaymentIntentResult(intent.Id, intent.ClientSecret);
    }

    public async Task<PaymentIntentResult> UpdatePaymentIntentAsync(
        string paymentIntentId, long amountInMinorUnits, CancellationToken ct = default)
    {
        var intent = await new PaymentIntentService(Client).UpdateAsync(
            paymentIntentId, new PaymentIntentUpdateOptions { Amount = amountInMinorUnits }, cancellationToken: ct);

        return new PaymentIntentResult(intent.Id, intent.ClientSecret);
    }

    public async Task<RefundResult> RefundAsync(string paymentIntentId, long? amountInMinorUnits, CancellationToken ct = default)
    {
        var refund = await new RefundService(Client).CreateAsync(new RefundCreateOptions
        {
            PaymentIntent = paymentIntentId,
            Amount = amountInMinorUnits,
        },
        // One refund per payment + amount, even if the request is repeated after a DB failure.
        new RequestOptions { IdempotencyKey = $"refund:{paymentIntentId}:{amountInMinorUnits}" },
        ct);

        return new RefundResult(refund.Id, refund.Status);
    }

    public PaymentWebhookEvent ParseWebhookEvent(string json, string signatureHeader)
    {
        // Throws StripeException if the signature is invalid → the controller returns 400.
        var stripeEvent = EventUtility.ConstructEvent(json, signatureHeader, _settings.WebhookSecret, throwOnApiVersionMismatch: false);

        var type = stripeEvent.Type switch
        {
            "payment_intent.succeeded" => PaymentEventType.Succeeded,
            "payment_intent.payment_failed" => PaymentEventType.Failed,
            _ => PaymentEventType.Other,
        };

        var intent = stripeEvent.Data.Object as PaymentIntent;
        return new PaymentWebhookEvent(
            stripeEvent.Id,
            type,
            intent?.Id,
            intent?.AmountReceived > 0 ? intent.AmountReceived : intent?.Amount ?? 0,
            intent?.LastPaymentError?.Message);
    }
}
