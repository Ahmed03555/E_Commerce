using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Application.Common.Dtos;

/// <summary>Shipping / user address (shared by Auth and Orders).</summary>
public sealed class AddressDto
{
    [Required, StringLength(50)] public string FirstName { get; init; } = default!;
    [Required, StringLength(50)] public string LastName { get; init; } = default!;
    [Required, StringLength(150)] public string Street { get; init; } = default!;
    [Required, StringLength(50)] public string City { get; init; } = default!;
    [Required, StringLength(50)] public string Country { get; init; } = default!;
}
