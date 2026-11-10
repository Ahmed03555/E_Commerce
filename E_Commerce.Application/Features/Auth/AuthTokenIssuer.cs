using E_Commerce.Application.Abstractions.Services;

namespace E_Commerce.Application.Features.Auth;

/// <summary>
/// Shared by Login / Register / Refresh: creates the JWT + a rotated refresh token.
/// Keeps the three handlers free of duplicated token code.
/// </summary>
internal sealed class AuthTokenIssuer(IIdentityService identity, ITokenService tokens, TimeProvider clock)
{
    public async Task<AuthResponse> IssueAsync(UserIdentity user, CancellationToken ct)
    {
        var roles = await identity.GetRolesAsync(user.Id, ct);
        var accessToken = tokens.CreateAccessToken(user, roles);

        var refreshToken = tokens.GenerateRefreshToken();
        await identity.AddRefreshTokenAsync(
            user.Id, tokens.HashToken(refreshToken), clock.GetUtcNow().Add(tokens.RefreshTokenLifetime), ct);

        return new AuthResponse(user.Email, user.DisplayName, accessToken.Token, accessToken.ExpiresAt, refreshToken, roles);
    }
}
