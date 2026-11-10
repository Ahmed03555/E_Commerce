using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common.Dtos;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Commands.CreateOrder;

/// <summary>Checkout: turns the basket into an order (buyer = the logged-in user).</summary>
public sealed record CreateOrderCommand : ICommand<OrderDto>
{
    [Required] public string BasketId { get; init; } = default!;
    [Range(1, int.MaxValue)] public int DeliveryMethodId { get; init; }
    [Required] public AddressDto ShipToAddress { get; init; } = default!;
    public PaymentMethod PaymentMethod { get; init; } = PaymentMethod.Card;
}
