using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Commands.ResetPassword;

internal sealed class ResetPasswordCommandHandler(IIdentityService identity) : ICommandHandler<ResetPasswordCommand>
{
    public Task<Result> Handle(ResetPasswordCommand command, CancellationToken ct) =>
        identity.ResetPasswordAsync(command.Email.Trim(), command.Token, command.NewPassword, ct);
}
