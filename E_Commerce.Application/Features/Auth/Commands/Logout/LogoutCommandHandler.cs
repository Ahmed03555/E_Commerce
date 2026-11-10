using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Commands.Logout;

internal sealed class LogoutCommandHandler(IIdentityService identity, ITokenService tokens) : ICommandHandler<LogoutCommand>
{
    public async Task<Result> Handle(LogoutCommand command, CancellationToken ct)
    {
        await identity.RevokeRefreshTokenAsync(tokens.HashToken(command.RefreshToken), null, ct);
        return Result.Ok();
    }
}
