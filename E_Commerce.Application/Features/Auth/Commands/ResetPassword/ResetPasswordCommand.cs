using E_Commerce.Application.Abstractions.Messaging;
using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Application.Features.Auth.Commands.ResetPassword;

public sealed record ResetPasswordCommand : ICommand
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; init; } = default!;
    [Required, StringLength(2000)] public string Token { get; init; } = default!;
    [Required, MinLength(8), StringLength(100)] public string NewPassword { get; init; } = default!;
}
