using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common.Dtos;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Commands.UpdateAddress;

internal sealed class UpdateAddressCommandHandler(IIdentityService identity, ICurrentUser currentUser)
    : ICommandHandler<UpdateAddressCommand, AddressDto>
{
    public async Task<Result<AddressDto>> Handle(UpdateAddressCommand command, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var result = await identity.UpdateAddressAsync(email, command.Address, ct);
        return result.IsSuccess ? command.Address : Result<AddressDto>.Fail(result.Errors);
    }
}
