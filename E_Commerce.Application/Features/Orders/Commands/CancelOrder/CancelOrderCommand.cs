using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Orders.Commands.CancelOrder;

/// <summary>
/// Customer (own order) or admin (any order) cancels an order that has not shipped yet.
/// Stock is released and card payments are refunded automatically.
/// </summary>
public sealed record CancelOrderCommand : ICommand
{
    [JsonIgnore] public Guid OrderId { get; init; }
    [StringLength(250)] public string? Reason { get; init; }
}
