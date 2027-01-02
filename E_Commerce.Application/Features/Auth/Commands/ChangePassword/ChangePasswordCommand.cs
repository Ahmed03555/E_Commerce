using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Auth;
using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Application.Features.Auth.Commands.ChangePassword;

public sealed record ChangePasswordCommand : ICommand<AuthResponse>
{
    [Required, StringLength(100)] public string CurrentPassword { get; init; } = default!;
    [Required, MinLength(8), StringLength(100)] public string NewPassword { get; init; } = default!;
}
