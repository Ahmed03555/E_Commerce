namespace E_Commerce.Application.Abstractions.Services;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    AccessToken CreateAccessToken(UserIdentity user, IEnumerable<string> roles);

    /// <summary>Cryptographically random opaque refresh token (returned to the client once).</summary>
    string GenerateRefreshToken();

    /// <summary>Only the SHA-256 hash of a refresh token is stored in the database.</summary>
    string HashToken(string token);

    TimeSpan RefreshTokenLifetime { get; }
}
