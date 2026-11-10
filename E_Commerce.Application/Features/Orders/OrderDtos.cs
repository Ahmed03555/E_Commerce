using E_Commerce.Application.Common;
using E_Commerce.Application.Common.Dtos;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders;

public sealed record OrderDto(
    Guid Id,
    string BuyerEmail,
    DateTimeOffset OrderDate,
    OrderStatus Status,
    PaymentMethod PaymentMethod,
    AddressDto ShipToAddress,
    string DeliveryMethod,
    decimal ShippingPrice,
    IReadOnlyList<OrderItemDto> Items,
    decimal SubTotal,
    decimal Discount,
    string? CouponCode,
    decimal Total,
    string? TrackingNumber,
    string? PaymentIntentId);

public sealed record OrderItemDto(int ProductId, string ProductName, string PictureUrl, decimal Price, int Quantity);

/// <summary>Light row for order lists (no items / address → fewer columns, faster).</summary>
public sealed record OrderSummaryDto(
    Guid Id,
    string BuyerEmail,
    DateTimeOffset OrderDate,
    OrderStatus Status,
    PaymentMethod PaymentMethod,
    decimal Total,
    int ItemsCount);

public sealed record DeliveryMethodDto(int Id, string ShortName, string Description, string DeliveryTime, decimal Price);

public enum OrderStatusAction
{
    StartProcessing = 0,
    Ship = 1,
    Deliver = 2,
}

internal static class OrderDtoExtensions
{
    public static OrderDto WithAbsoluteUrls(this OrderDto order, IImageUrlBuilder urls) => order with
    {
        Items = order.Items.Select(i => i with { PictureUrl = urls.Build(i.PictureUrl) }).ToList(),
    };
}
