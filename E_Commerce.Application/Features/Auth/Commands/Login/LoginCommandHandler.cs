using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Commands.Login;

internal sealed class LoginCommandHandler(IIdentityService identity, AuthTokenIssuer issuer)
    : ICommandHandler<LoginCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> Handle(LoginCommand command, CancellationToken ct)
    {
        // Password is checked BEFORE any token is created (the old code created it first).
        var user = await identity.ValidateCredentialsAsync(command.Email.Trim(), command.Password, ct);
        if (user.IsFailure) return Result<AuthResponse>.Fail(user.Errors);

        return await issuer.IssueAsync(user.Value, ct);
    }
}
