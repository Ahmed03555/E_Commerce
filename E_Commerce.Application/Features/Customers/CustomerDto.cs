namespace E_Commerce.Application.Features.Customers;

public sealed record CustomerDto(
    string Id,
    string Email,
    string DisplayName,
    string UserName,
    string? PhoneNumber,
    string? City,
    string? Country);
