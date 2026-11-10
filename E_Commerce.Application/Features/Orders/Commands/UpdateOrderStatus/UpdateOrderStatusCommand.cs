using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Orders.Commands.UpdateOrderStatus;

/// <summary>Admin fulfilment workflow: Processing → Shipped (tracking number) → Delivered.</summary>
public sealed record UpdateOrderStatusCommand : ICommand
{
    [JsonIgnore] public Guid OrderId { get; init; }
    public OrderStatusAction Action { get; init; }
    [StringLength(100)] public string? TrackingNumber { get; init; }
}
