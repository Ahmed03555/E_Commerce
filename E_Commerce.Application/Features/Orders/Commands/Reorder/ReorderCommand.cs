using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Domain.Entities.Orders;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace E_Commerce.Application.Features.Orders.Commands.Reorder;

public sealed record ReorderCommand : ICommand<BasketDto>
{
    [JsonIgnore] public Guid OrderId { get; init; }
    [Required, StringLength(100)] public string BasketId { get; init; } = default!;
}
