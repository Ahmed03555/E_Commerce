using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Invoices.Queries.GetInvoiceByOrder;

public sealed record GetInvoiceByOrderQuery(Guid OrderId) : IQuery<InvoiceDto>;
