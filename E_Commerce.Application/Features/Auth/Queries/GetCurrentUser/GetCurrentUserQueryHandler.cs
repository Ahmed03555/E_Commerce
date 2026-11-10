using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common.Dtos;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Queries.GetCurrentUser;

internal sealed class GetCurrentUserQueryHandler(IIdentityService identity, ICurrentUser currentUser)
    : IQueryHandler<GetCurrentUserQuery, CurrentUserDto>
{
    public async Task<Result<CurrentUserDto>> Handle(GetCurrentUserQuery query, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var user = await identity.FindByEmailAsync(email, ct);
        if (user is null) return Error.NotFound("User.NotFound", "User was not found.");

        var roles = await identity.GetRolesAsync(user.Id, ct);
        return new CurrentUserDto(user.Id, user.Email, user.DisplayName, user.UserName, roles);
    }
}
