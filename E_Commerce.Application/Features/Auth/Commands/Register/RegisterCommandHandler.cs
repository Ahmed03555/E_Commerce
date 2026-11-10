using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Commands.Register;

internal sealed class RegisterCommandHandler(IIdentityService identity, AuthTokenIssuer issuer)
    : ICommandHandler<RegisterCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> Handle(RegisterCommand command, CancellationToken ct)
    {
        if (await identity.EmailExistsAsync(command.Email, ct))
            return Error.Conflict("Auth.EmailTaken", "This email is already registered.");

        var created = await identity.CreateUserAsync(
            new NewUser(command.Email.Trim(), command.Password, command.DisplayName.Trim(), command.UserName.Trim(), command.PhoneNumber),
            ct);
        if (created.IsFailure) return Result<AuthResponse>.Fail(created.Errors);

        return await issuer.IssueAsync(created.Value, ct);
    }
}
