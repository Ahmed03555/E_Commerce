using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Features.Auth;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Commands.ChangePassword;

internal sealed class ChangePasswordCommandHandler(
    IIdentityService identity, ICurrentUser currentUser, AuthTokenIssuer issuer)
    : ICommandHandler<ChangePasswordCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> Handle(ChangePasswordCommand command, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var changed = await identity.ChangePasswordAsync(email, command.CurrentPassword, command.NewPassword, ct);
        if (changed.IsFailure) return Result<AuthResponse>.Fail(changed.Errors);

        var user = await identity.FindByEmailAsync(email, ct);
        if (user is null) return Error.Unauthorized();

        await identity.RevokeAllRefreshTokensAsync(user.Id, ct); // sign out other devices
        return await issuer.IssueAsync(user, ct);
    }
}
