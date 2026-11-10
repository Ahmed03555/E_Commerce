using E_Commerce.Application.Features.Orders;
using E_Commerce.Domain.Entities.Invoices;

namespace E_Commerce.Application.Features.Invoices;

public sealed record InvoiceDto(
    string InvoiceNumber,
    Guid OrderId,
    string CustomerEmail,
    DateTimeOffset IssuedAt,
    InvoiceStatus Status,
    decimal SubTotal,
    decimal Discount,
    decimal Shipping,
    decimal Total,
    IReadOnlyList<OrderItemDto> Items);
