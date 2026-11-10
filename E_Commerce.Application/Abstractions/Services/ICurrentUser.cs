namespace E_Commerce.Application.Abstractions.Services;

/// <summary>
/// The authenticated user of the current request (read from the JWT).
/// Handlers use this instead of trusting an email sent by the client.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    string? UserId { get; }
    string? Email { get; }
    string? UserName { get; }
    bool IsInRole(string role);
    bool IsAdmin { get; }
}
