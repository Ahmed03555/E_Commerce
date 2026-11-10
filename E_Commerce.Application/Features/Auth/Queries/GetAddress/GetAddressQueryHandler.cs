using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common.Dtos;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Queries.GetAddress;

internal sealed class GetAddressQueryHandler(IIdentityService identity, ICurrentUser currentUser)
    : IQueryHandler<GetAddressQuery, AddressDto>
{
    public async Task<Result<AddressDto>> Handle(GetAddressQuery query, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var address = await identity.GetAddressAsync(email, ct);
        return address is null ? Error.NotFound("Address.NotFound", "No address saved yet.") : address;
    }
}
