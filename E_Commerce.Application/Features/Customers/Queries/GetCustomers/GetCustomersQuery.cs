using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Customers.Queries.GetCustomers;

/// <summary>Admin: customer list (CRM).</summary>
public sealed record GetCustomersQuery : PagedQuery, IQuery<PaginatedResult<CustomerDto>>
{
    public string? Search { get; init; }
}
