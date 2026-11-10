using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using E_Commerce.Domain.Entities.Purchasing;

namespace E_Commerce.Application.Features.Suppliers;

public sealed record SupplierDto(
    int Id, string Name, string? ContactName, string? Email, string? Phone, string? Address, bool IsActive);

/// <summary>Shared body of create / update supplier.</summary>
public abstract record SupplierFields
{
    [Required, StringLength(150)] public string Name { get; init; } = default!;
    [StringLength(100)] public string? ContactName { get; init; }
    [EmailAddress, StringLength(256)] public string? Email { get; init; }
    [Phone, StringLength(30)] public string? Phone { get; init; }
    [StringLength(300)] public string? Address { get; init; }
}

internal static class SupplierProjections
{
    public static readonly Expression<Func<Supplier, SupplierDto>> ToDto =
        s => new SupplierDto(s.Id, s.Name, s.ContactName, s.Email, s.Phone, s.Address, s.IsActive);

    public static SupplierDto ToDtoInMemory(this Supplier s) =>
        new(s.Id, s.Name, s.ContactName, s.Email, s.Phone, s.Address, s.IsActive);
}
