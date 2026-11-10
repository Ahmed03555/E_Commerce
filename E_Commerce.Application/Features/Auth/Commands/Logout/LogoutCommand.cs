using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Auth.Commands.Logout;

/// <summary>Revokes the refresh token (the short-lived JWT simply expires).</summary>
public sealed record LogoutCommand([property: Required] string RefreshToken) : ICommand;
