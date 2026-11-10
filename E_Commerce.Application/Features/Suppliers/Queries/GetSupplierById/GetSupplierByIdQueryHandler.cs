using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Suppliers.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Purchasing;

namespace E_Commerce.Application.Features.Suppliers.Queries.GetSupplierById;

internal sealed class GetSupplierByIdQueryHandler(IReadRepository<Supplier> suppliers)
    : IQueryHandler<GetSupplierByIdQuery, SupplierDto>
{
    public async Task<Result<SupplierDto>> Handle(GetSupplierByIdQuery query, CancellationToken ct)
    {
        var supplier = await suppliers.FirstOrDefaultAsync(
            new SupplierByIdSpecification(query.Id), SupplierProjections.ToDto, ct);
        return supplier is null ? SupplierErrors.NotFound(query.Id) : supplier;
    }
}
