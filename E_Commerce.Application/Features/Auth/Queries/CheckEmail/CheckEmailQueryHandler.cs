using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common.Dtos;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Auth.Queries.CheckEmail;

internal sealed class CheckEmailQueryHandler(IIdentityService identity) : IQueryHandler<CheckEmailQuery, bool>
{
    public async Task<Result<bool>> Handle(CheckEmailQuery query, CancellationToken ct) =>
        await identity.EmailExistsAsync(query.Email.Trim(), ct);
}
