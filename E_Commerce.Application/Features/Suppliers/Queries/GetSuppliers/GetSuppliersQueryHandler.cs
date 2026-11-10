using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Suppliers.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Purchasing;

namespace E_Commerce.Application.Features.Suppliers.Queries.GetSuppliers;

internal sealed class GetSuppliersQueryHandler(IReadRepository<Supplier> suppliers)
    : IQueryHandler<GetSuppliersQuery, PaginatedResult<SupplierDto>>
{
    public async Task<Result<PaginatedResult<SupplierDto>>> Handle(GetSuppliersQuery query, CancellationToken ct)
    {
        var pageTask = suppliers.ListAsync(
            new SuppliersFilterSpecification(query.Search, query.PageIndex, query.PageSize), SupplierProjections.ToDto, ct);
        var countTask = suppliers.CountAsync(new SuppliersFilterSpecification(query.Search), ct);

        await Task.WhenAll(pageTask, countTask);
        return new PaginatedResult<SupplierDto>(pageTask.Result, countTask.Result, query.PageIndex, query.PageSize);
    }
}
