using System.Linq.Expressions;
using E_Commerce.Application.Common.Dtos;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders;

/// <summary>
/// SQL projections: the order, its address (owned columns), the delivery method name
/// (JOIN) and its items are loaded in ONE round-trip, selecting only needed columns.
/// This replaces the old "load orders, then lazily touch DeliveryMethod/Items" N+1 pattern.
/// </summary>
internal static class OrderProjections
{
    public static readonly Expression<Func<Order, OrderDto>> ToDto = o => new OrderDto(
        o.Id,
        o.BuyerEmail,
        o.OrderDate,
        o.Status,
        o.PaymentMethod,
        new AddressDto
        {
            FirstName = o.ShipToAddress.FirstName,
            LastName = o.ShipToAddress.LastName,
            Street = o.ShipToAddress.Street,
            City = o.ShipToAddress.City,
            Country = o.ShipToAddress.Country,
        },
        o.DeliveryMethod.ShortName,
        o.ShippingPrice,
        o.Items
            .Select(i => new OrderItemDto(
                i.ItemOrdered.ProductId, i.ItemOrdered.ProductName, i.ItemOrdered.PictureUrl, i.Price, i.Quantity))
            .ToList(),
        o.SubTotal,
        o.Discount,
        o.CouponCode,
        o.SubTotal - o.Discount + o.ShippingPrice,
        o.TrackingNumber,
        o.PaymentIntentId);

    public static readonly Expression<Func<Order, OrderSummaryDto>> ToSummary = o => new OrderSummaryDto(
        o.Id,
        o.BuyerEmail,
        o.OrderDate,
        o.Status,
        o.PaymentMethod,
        o.SubTotal - o.Discount + o.ShippingPrice,
        o.Items.Sum(i => i.Quantity));
}
