using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Invoices.Specifications;
using E_Commerce.Application.Features.Orders;
using E_Commerce.Application.Features.Orders.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Invoices;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Invoices.Queries.GetInvoiceByOrder;

internal sealed class GetInvoiceByOrderQueryHandler(
    IReadRepository<Invoice> invoices,
    IReadRepository<Order> orders,
    ICurrentUser currentUser,
    IImageUrlBuilder urls)
    : IQueryHandler<GetInvoiceByOrderQuery, InvoiceDto>
{
    private sealed record InvoiceHeader(string Number, string Email, DateTimeOffset IssuedAt, InvoiceStatus Status,
        decimal SubTotal, decimal Discount, decimal Shipping, decimal Total);

    public async Task<Result<InvoiceDto>> Handle(GetInvoiceByOrderQuery query, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();
        var owner = currentUser.IsAdmin ? null : email;

        // Header and lines are independent → parallel.
        var headerTask = invoices.FirstOrDefaultAsync(
            new InvoiceByOrderSpecification(query.OrderId, owner),
            i => new InvoiceHeader(i.InvoiceNumber, i.CustomerEmail, i.IssuedAt, i.Status, i.SubTotal, i.Discount, i.Shipping, i.Total),
            ct);
        var itemsTask = orders.FirstOrDefaultAsync(
            new OrderByIdSpecification(query.OrderId, owner),
            o => o.Items.Select(i => new OrderItemDto(
                i.ItemOrdered.ProductId, i.ItemOrdered.ProductName, i.ItemOrdered.PictureUrl, i.Price, i.Quantity)).ToList(),
            ct);

        await Task.WhenAll(headerTask, itemsTask);

        if (headerTask.Result is not { } h)
            return Error.NotFound("Invoice.NotFound", "No invoice for this order yet (it is issued after payment).");

        var items = (itemsTask.Result ?? []).Select(i => i with { PictureUrl = urls.Build(i.PictureUrl) }).ToList();
        return new InvoiceDto(h.Number, query.OrderId, h.Email, h.IssuedAt, h.Status, h.SubTotal, h.Discount, h.Shipping, h.Total, items);
    }
}
