using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Application.Features.Orders.Services;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using Microsoft.Extensions.Options;

namespace E_Commerce.Application.Features.Payments.Commands.CreateOrUpdatePaymentIntent;

internal sealed class CreateOrUpdatePaymentIntentCommandHandler(
    IBasketRepository baskets,
    OrderPricingService pricing,
    IPaymentGateway gateway,
    IOptions<PaymentSettings> settings)
    : ICommandHandler<CreateOrUpdatePaymentIntentCommand, BasketDto>
{
    public async Task<Result<BasketDto>> Handle(CreateOrUpdatePaymentIntentCommand command, CancellationToken ct)
    {
        var basket = await baskets.GetAsync(command.BasketId, ct);
        if (basket is null) return BasketErrors.NotFound(command.BasketId);
        if (basket.DeliveryMethodId is not { } deliveryMethodId) return BasketErrors.DeliveryMethodRequired;

        // Same pricing as the order → Stripe amount == order total (coupon included).
        var priced = await pricing.PriceAsync(basket, deliveryMethodId, ct);
        if (priced.IsFailure) return Result<BasketDto>.Fail(priced.Errors);

        var price = priced.Value;
        foreach (var item in basket.Items)
            item.Price = price.Lines.First(l => l.ProductId == item.Id).UnitPrice;
        basket.ShippingPrice = price.Shipping;

        // FIX: amount is converted to cents exactly once (the old code multiplied by 100 twice).
        var amount = Money.ToMinorUnits(price.Total);

        if (string.IsNullOrEmpty(basket.PaymentIntentId))
        {
            var intent = await gateway.CreatePaymentIntentAsync(
                amount, settings.Value.DefaultCurrency,
                new Dictionary<string, string> { ["basketId"] = basket.Id }, ct);
            basket.PaymentIntentId = intent.PaymentIntentId;
            basket.ClientSecret = intent.ClientSecret;
        }
        else
        {
            await gateway.UpdatePaymentIntentAsync(basket.PaymentIntentId, amount, ct);
        }

        var saved = await baskets.UpsertAsync(basket, ct: ct);
        return saved is null ? BasketErrors.SaveFailed : saved.ToDto();
    }
}
