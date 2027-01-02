using System.ComponentModel.DataAnnotations;
using E_Commerce.Domain.Entities.Baskets;

namespace E_Commerce.Application.Features.Basket;

public sealed record BasketDto
{
    [Required, StringLength(100)] public string Id { get; init; } = default!;
    [MaxLength(100, ErrorMessage = "A basket can hold at most 100 lines.")]
    public List<BasketItemDto> Items { get; init; } = [];
    public int? DeliveryMethodId { get; init; }
    public decimal? ShippingPrice { get; init; }
    [StringLength(50)] public string? CouponCode { get; init; }
    public string? PaymentIntentId { get; init; }
    public string? ClientSecret { get; init; }
}

public sealed record BasketItemDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Product id is required.")]
    public int Id { get; init; }

    [Required] public string Name { get; init; } = default!;
    public string PictureUrl { get; init; } = string.Empty;
    [Range(0, 1_000_000)] public decimal Price { get; init; }
    [Range(1, 100)] public int Quantity { get; init; }
}

/// <summary>Manual mapping (faster than AutoMapper and no license needed).</summary>
internal static class BasketMappings
{
    public static BasketDto ToDto(this CustomerBasket basket) => new()
    {
        Id = basket.Id,
        Items = basket.Items.Select(i => new BasketItemDto
        {
            Id = i.Id,
            Name = i.Name,
            PictureUrl = i.PictureUrl,
            Price = i.Price,
            Quantity = i.Quantity,
        }).ToList(),
        DeliveryMethodId = basket.DeliveryMethodId,
        ShippingPrice = basket.ShippingPrice,
        CouponCode = basket.CouponCode,
        PaymentIntentId = basket.PaymentIntentId,
        ClientSecret = basket.ClientSecret,
    };

    public static CustomerBasket ToEntity(this BasketDto dto) => new()
    {
        Id = dto.Id,
        Items = dto.Items.Select(i => new BasketItem
        {
            Id = i.Id,
            Name = i.Name,
            PictureUrl = i.PictureUrl,
            Price = i.Price,
            Quantity = i.Quantity,
        }).ToList(),
        DeliveryMethodId = dto.DeliveryMethodId,
        ShippingPrice = dto.ShippingPrice,
        CouponCode = dto.CouponCode?.Trim().ToUpperInvariant(),
        PaymentIntentId = dto.PaymentIntentId,
        ClientSecret = dto.ClientSecret,
    };
}
