using E_Commerce.Application.Common.Dtos;
using E_Commerce.Application.Features.Customers;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Abstractions.Services;

public sealed record UserIdentity(string Id, string Email, string DisplayName, string UserName);

public sealed record NewUser(string Email, string Password, string DisplayName, string UserName, string? PhoneNumber);

/// <summary>Wraps ASP.NET Core Identity so the Application layer stays framework-agnostic.</summary>
public interface IIdentityService
{
    Task<UserIdentity?> FindByEmailAsync(string email, CancellationToken ct = default);

    /// <summary>Checks the password and handles lock-out after repeated failures.</summary>
    Task<Result<UserIdentity>> ValidateCredentialsAsync(string email, string password, CancellationToken ct = default);

    Task<Result<UserIdentity>> CreateUserAsync(NewUser user, CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetRolesAsync(string userId, CancellationToken ct = default);

    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);

    Task<AddressDto?> GetAddressAsync(string email, CancellationToken ct = default);

    Task<Result> UpdateAddressAsync(string email, AddressDto address, CancellationToken ct = default);

    // ---------------- Refresh tokens ----------------
    Task AddRefreshTokenAsync(string userId, string tokenHash, DateTimeOffset expiresAt, CancellationToken ct = default);

    Task<UserIdentity?> GetUserByActiveRefreshTokenAsync(string tokenHash, CancellationToken ct = default);

    /// <summary>False when the token was already revoked (or never existed).</summary>
    Task<bool> RevokeRefreshTokenAsync(string tokenHash, string? replacedByTokenHash, CancellationToken ct = default);

    Task RevokeAllRefreshTokensAsync(string userId, CancellationToken ct = default);

    // ---------------- Account ----------------
    Task<Result> UpdateProfileAsync(string email, string displayName, string? phoneNumber, CancellationToken ct = default);

    Task<Result> ChangePasswordAsync(string email, string currentPassword, string newPassword, CancellationToken ct = default);

    /// <summary>Null when there is no such account.</summary>
    Task<string?> CreatePasswordResetTokenAsync(string email, CancellationToken ct = default);

    Task<Result> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken ct = default);

    // ---------------- Admin ----------------
    Task<PaginatedResult<CustomerDto>> GetCustomersAsync(int pageIndex, int pageSize, string? search, CancellationToken ct = default);

    Task<Result> AssignRoleAsync(string email, string role, CancellationToken ct = default);
}
