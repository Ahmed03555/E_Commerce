using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Suppliers;

internal static class SupplierErrors
{
    public static Error NotFound(int id) => Error.NotFound("Supplier.NotFound", $"Supplier {id} was not found.");
}
