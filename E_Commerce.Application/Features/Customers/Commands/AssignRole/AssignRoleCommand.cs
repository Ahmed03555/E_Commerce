using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Customers.Commands.AssignRole;

/// <summary>SuperAdmin: give a user the Admin (or another) role.</summary>
public sealed record AssignRoleCommand : ICommand
{
    [Required, EmailAddress] public string Email { get; init; } = default!;
    [Required] public string Role { get; init; } = default!;
}
