using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Commands.ForgotPassword;

internal sealed class ForgotPasswordCommandHandler(IBackgroundJobService jobs) : ICommandHandler<ForgotPasswordCommand>
{
    public Task<Result> Handle(ForgotPasswordCommand command, CancellationToken ct)
    {
        // No lookup here: same answer and same timing whether or not the account exists.
        var email = command.Email.Trim();
        jobs.Enqueue<IAccountEmailJob>(job => job.SendPasswordResetAsync(email));
        return Task.FromResult(Result.Ok());
    }
}
