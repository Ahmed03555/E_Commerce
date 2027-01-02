using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Commands.UpdateProfile;

internal sealed class UpdateProfileCommandHandler(IIdentityService identity, ICurrentUser currentUser)
    : ICommandHandler<UpdateProfileCommand>
{
    public async Task<Result> Handle(UpdateProfileCommand command, CancellationToken ct) =>
        currentUser.Email is { } email
            ? await identity.UpdateProfileAsync(email, command.DisplayName.Trim(), command.PhoneNumber, ct)
            : Result.Fail(Error.Unauthorized());
}
