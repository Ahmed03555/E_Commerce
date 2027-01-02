using E_Commerce.Application.Abstractions.Messaging;
using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Application.Features.Auth.Commands.ForgotPassword;

public sealed record ForgotPasswordCommand : ICommand
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; init; } = default!;
}
