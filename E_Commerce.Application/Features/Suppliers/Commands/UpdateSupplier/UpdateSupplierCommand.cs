using System.Text.Json.Serialization;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Suppliers.Commands.UpdateSupplier;

public sealed record UpdateSupplierCommand : SupplierFields, ICommand<SupplierDto>
{
    [JsonIgnore] public int Id { get; init; }
    public bool IsActive { get; init; } = true;
}
