using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Auth.Commands.RefreshToken;

/// <summary>Exchange a valid refresh token for a new JWT (the old refresh token is revoked = rotation).</summary>
public sealed record RefreshTokenCommand([property: Required] string RefreshToken) : ICommand<AuthResponse>;
