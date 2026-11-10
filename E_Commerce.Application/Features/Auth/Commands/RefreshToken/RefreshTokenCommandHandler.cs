using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Commands.RefreshToken;

internal sealed class RefreshTokenCommandHandler(IIdentityService identity, ITokenService tokens, AuthTokenIssuer issuer)
    : ICommandHandler<RefreshTokenCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> Handle(RefreshTokenCommand command, CancellationToken ct)
    {
        var oldHash = tokens.HashToken(command.RefreshToken);
        var user = await identity.GetUserByActiveRefreshTokenAsync(oldHash, ct);
        if (user is null)
            return Error.Unauthorized("Auth.InvalidRefreshToken", "The refresh token is invalid or expired.");

        var response = await issuer.IssueAsync(user, ct);
        await identity.RevokeRefreshTokenAsync(oldHash, tokens.HashToken(response.RefreshToken), ct);
        return response;
    }
}
