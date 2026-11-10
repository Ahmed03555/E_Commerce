using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Basket;

namespace E_Commerce.Application.Features.Payments.Commands.CreateOrUpdatePaymentIntent;

/// <summary>
/// Creates (or updates the amount of) the Stripe PaymentIntent for a basket and returns the
/// basket with <c>clientSecret</c> for Stripe.js on the frontend.
/// </summary>
public sealed record CreateOrUpdatePaymentIntentCommand(string BasketId) : ICommand<BasketDto>;
