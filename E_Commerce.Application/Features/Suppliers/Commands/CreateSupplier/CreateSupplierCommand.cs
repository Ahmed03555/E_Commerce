using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Suppliers.Commands.CreateSupplier;

public sealed record CreateSupplierCommand : SupplierFields, ICommand<SupplierDto>;
