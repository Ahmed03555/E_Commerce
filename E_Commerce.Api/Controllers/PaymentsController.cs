using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Application.Features.Payments.Commands.CreateOrUpdatePaymentIntent;
using E_Commerce.Application.Features.Payments.Commands.ReceivePaymentWebhook;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace E_Commerce.Api.Controllers;

[Route("api/payments")]
public sealed class PaymentsController : ApiController
{
    /// <summary>Stripe publishable key for Stripe.js (safe to expose).</summary>
    [HttpGet("config")]
    public ActionResult<object> GetConfig([FromServices] IOptions<PaymentSettings> settings) =>
        Ok(new { publishableKey = settings.Value.PublishableKey, currency = settings.Value.DefaultCurrency });

    /// <summary>Creates / updates the PaymentIntent of a basket → returns the basket with clientSecret.</summary>
    [Authorize]
    [HttpPost("{basketId}")]
    public async Task<ActionResult<BasketDto>> CreateOrUpdateIntent(string basketId, CancellationToken ct) =>
        FromResult(await Sender.Send(new CreateOrUpdatePaymentIntentCommand(basketId), ct));

    /// <summary>Stripe → us. Signature verified, processed in the background, answered immediately.</summary>
    [HttpPost("webhook")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public async Task<ActionResult> Webhook(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(ct);
        var signature = Request.Headers["Stripe-Signature"].ToString();

        var result = await Sender.Send(new ReceivePaymentWebhookCommand(payload, signature), ct);
        return result.IsSuccess ? Ok() : BadRequest();
    }
}
