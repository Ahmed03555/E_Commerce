using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Auth.Commands.Login;

public sealed record LoginCommand : ICommand<AuthResponse>
{
    [Required, EmailAddress] public string Email { get; init; } = default!;
    [Required] public string Password { get; init; } = default!;
}
