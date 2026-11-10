using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Orders.Commands.RefundOrder;

/// <summary>Admin: full refund of a card order through Stripe.</summary>
public sealed record RefundOrderCommand : ICommand
{
    [JsonIgnore] public Guid OrderId { get; init; }
    [StringLength(250)] public string? Reason { get; init; }

    /// <summary>For delivered orders: put the returned items back into stock.</summary>
    public bool RestockReturnedItems { get; init; }
}
