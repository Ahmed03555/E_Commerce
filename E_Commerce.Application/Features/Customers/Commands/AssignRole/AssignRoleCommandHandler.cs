using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Customers.Commands.AssignRole;

internal sealed class AssignRoleCommandHandler(IIdentityService identity) : ICommandHandler<AssignRoleCommand>
{
    public async Task<Result> Handle(AssignRoleCommand command, CancellationToken ct)
    {
        if (!Roles.All.Contains(command.Role))
            return Error.Validation("Role.Invalid", $"Role must be one of: {string.Join(", ", Roles.All)}.");

        return await identity.AssignRoleAsync(command.Email.Trim(), command.Role, ct);
    }
}
