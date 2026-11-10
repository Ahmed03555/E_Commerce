namespace E_Commerce.Application.Features.Auth;

/// <summary>Returned after login / register / refresh.</summary>
public sealed record AuthResponse(
    string Email,
    string DisplayName,
    string Token,
    DateTimeOffset ExpiresAt,
    string RefreshToken,
    IReadOnlyList<string> Roles);

public sealed record CurrentUserDto(string Id, string Email, string DisplayName, string UserName, IReadOnlyList<string> Roles);
