using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Commands.LogoutAll;

internal sealed class LogoutAllCommandHandler(IIdentityService identity, ICurrentUser currentUser)
    : ICommandHandler<LogoutAllCommand>
{
    public async Task<Result> Handle(LogoutAllCommand command, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId) return Result.Fail(Error.Unauthorized());

        await identity.RevokeAllRefreshTokensAsync(userId, ct);
        return Result.Ok();
    }
}
