using E_Commerce.Application.Abstractions.Messaging;
using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Application.Features.Auth.Commands.UpdateProfile;

public sealed record UpdateProfileCommand : ICommand
{
    [Required, StringLength(100)] public string DisplayName { get; init; } = default!;
    [Phone, StringLength(30)] public string? PhoneNumber { get; init; }
}
