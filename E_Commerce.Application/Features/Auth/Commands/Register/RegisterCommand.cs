using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Auth.Commands.Register;

public sealed record RegisterCommand : ICommand<AuthResponse>
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; init; } = default!;
    [Required, MinLength(8), StringLength(100)] public string Password { get; init; } = default!;
    [Required, StringLength(100)] public string DisplayName { get; init; } = default!;
    [Required, StringLength(50), RegularExpression("^[a-zA-Z0-9._-]+$", ErrorMessage = "UserName may contain letters, digits, '.', '_' and '-' only.")]
    public string UserName { get; init; } = default!;
    [Phone] public string? PhoneNumber { get; init; }
}
