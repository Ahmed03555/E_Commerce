using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Customers.Queries.GetCustomers;

internal sealed class GetCustomersQueryHandler(IIdentityService identity)
    : IQueryHandler<GetCustomersQuery, PaginatedResult<CustomerDto>>
{
    public async Task<Result<PaginatedResult<CustomerDto>>> Handle(GetCustomersQuery query, CancellationToken ct) =>
        await identity.GetCustomersAsync(query.PageIndex, query.PageSize, query.Search?.Trim(), ct);
}
