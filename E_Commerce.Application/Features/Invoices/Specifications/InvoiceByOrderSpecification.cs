using E_Commerce.Domain.Entities.Invoices;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Application.Features.Invoices.Specifications;

internal sealed class InvoiceByOrderSpecification : Specification<Invoice>
{
    public InvoiceByOrderSpecification(Guid orderId, string? customerEmail = null, bool tracking = false)
        : base(i => i.OrderId == orderId)
    {
        if (customerEmail is not null) And(i => i.CustomerEmail == customerEmail);
        if (tracking) EnableTracking();
    }
}
