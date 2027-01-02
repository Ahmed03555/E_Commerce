using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Application.Features.Orders;

public sealed record DeliveryMethodInput
{
    [Required, StringLength(50)] public string ShortName { get; init; } = default!;
    [Required, StringLength(100)] public string Description { get; init; } = default!;
    [Required, StringLength(50)] public string DeliveryTime { get; init; } = default!;
    [Range(0, 100_000)] public decimal Price { get; init; }
}
