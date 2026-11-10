using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Suppliers.Queries.GetSupplierById;

public sealed record GetSupplierByIdQuery(int Id) : IQuery<SupplierDto>;
