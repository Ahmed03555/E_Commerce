using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Suppliers.Queries.GetSuppliers;

public sealed record GetSuppliersQuery : PagedQuery, IQuery<PaginatedResult<SupplierDto>>
{
    public string? Search { get; init; }
}
