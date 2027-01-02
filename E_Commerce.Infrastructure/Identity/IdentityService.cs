using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Application.Common.Dtos;
using E_Commerce.Application.Features.Customers;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Identity;

internal sealed class IdentityService(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    StoreIdentityDbContext db,
    TimeProvider clock) : IIdentityService
{
    public async Task<UserIdentity?> FindByEmailAsync(string email, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is null ? null : ToIdentity(user);
    }

    public async Task<Result<UserIdentity>> ValidateCredentialsAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null) return Error.InvalidCredential(); // same message → no user enumeration

        if (await userManager.IsLockedOutAsync(user))
            return Error.Forbidden("Auth.LockedOut", "Too many failed attempts. Try again in a few minutes.");

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.AccessFailedAsync(user); // brute-force protection (lock-out)
            return Error.InvalidCredential();
        }

        if (await userManager.GetAccessFailedCountAsync(user) > 0)
            await userManager.ResetAccessFailedCountAsync(user);

        return ToIdentity(user);
    }

    public async Task<Result<UserIdentity>> CreateUserAsync(NewUser newUser, CancellationToken ct = default)
    {
        var user = new ApplicationUser
        {
            Email = newUser.Email,
            UserName = newUser.UserName,
            DisplayName = newUser.DisplayName,
            PhoneNumber = newUser.PhoneNumber,
        };

        var created = await userManager.CreateAsync(user, newUser.Password);
        if (!created.Succeeded) return Result<UserIdentity>.Fail(ToErrors(created));

        await userManager.AddToRoleAsync(user, Roles.Customer);
        return ToIdentity(user);
    }

    public async Task<IReadOnlyList<string>> GetRolesAsync(string userId, CancellationToken ct = default) =>
        await (from userRole in db.UserRoles.AsNoTracking()
               join role in db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
               where userRole.UserId == userId
               select role.Name!).ToListAsync(ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
    {
        var normalized = userManager.NormalizeEmail(email);
        return db.Users.AsNoTracking().AnyAsync(u => u.NormalizedEmail == normalized, ct); // uses EmailIndex
    }

    public async Task<AddressDto?> GetAddressAsync(string email, CancellationToken ct = default)
    {
        var normalized = userManager.NormalizeEmail(email);
        return await db.Addresses.AsNoTracking()
            .Where(a => a.User.NormalizedEmail == normalized)
            .Select(a => new AddressDto
            {
                FirstName = a.FirstName,
                LastName = a.LastName,
                Street = a.Street,
                City = a.City,
                Country = a.Country,
            })
            .FirstOrDefaultAsync(ct);
    }

    public async Task<Result> UpdateAddressAsync(string email, AddressDto address, CancellationToken ct = default)
    {
        var normalized = userManager.NormalizeEmail(email);
        var user = await db.Users.Include(u => u.Address).FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);
        if (user is null) return Error.NotFound("User.NotFound", "User was not found.");

        user.Address ??= new Address { UserId = user.Id };
        user.Address.FirstName = address.FirstName;
        user.Address.LastName = address.LastName;
        user.Address.Street = address.Street;
        user.Address.City = address.City;
        user.Address.Country = address.Country;

        await db.SaveChangesAsync(ct);
        return Result.Ok();
    }

    // ---------------------------- Refresh tokens ----------------------------

    public async Task AddRefreshTokenAsync(string userId, string tokenHash, DateTimeOffset expiresAt, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        db.RefreshTokens.Add(new RefreshToken { UserId = userId, TokenHash = tokenHash, CreatedAt = now, ExpiresAt = expiresAt });

        // House-keeping: drop this user's expired tokens in the same round-trip budget.
        await db.RefreshTokens.Where(t => t.UserId == userId && t.ExpiresAt < now).ExecuteDeleteAsync(ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task<UserIdentity?> GetUserByActiveRefreshTokenAsync(string tokenHash, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        return await (from token in db.RefreshTokens.AsNoTracking()
                      join user in db.Users.AsNoTracking() on token.UserId equals user.Id
                      where token.TokenHash == tokenHash && token.RevokedAt == null && token.ExpiresAt > now
                      select new UserIdentity(user.Id, user.Email!, user.DisplayName, user.UserName!))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<bool> RevokeRefreshTokenAsync(string tokenHash, string? replacedByTokenHash, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        return await db.RefreshTokens
            .Where(t => t.TokenHash == tokenHash && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.RevokedAt, now)
                .SetProperty(t => t.ReplacedByTokenHash, replacedByTokenHash), ct) == 1;
    }

    public async Task RevokeAllRefreshTokensAsync(string userId, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
    }

    // ---------------------------- Account ----------------------------
    public async Task<Result> UpdateProfileAsync(string email, string displayName, string? phoneNumber, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null) return Error.NotFound("User.NotFound", "User was not found.");

        user.DisplayName = displayName;
        user.PhoneNumber = phoneNumber;
        var result = await userManager.UpdateAsync(user);
        return result.Succeeded ? Result.Ok() : Result.Fail(ToErrors(result));
    }

    public async Task<Result> ChangePasswordAsync(string email, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null) return Error.NotFound("User.NotFound", "User was not found.");
        if (await userManager.IsLockedOutAsync(user))
            return Error.Forbidden("Auth.LockedOut", "Too many failed attempts. Try again in a few minutes.");

        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (result.Succeeded) return Result.Ok();

        if (result.Errors.Any(e => e.Code == "PasswordMismatch"))
            await userManager.AccessFailedAsync(user); // a stolen access token can't guess forever
        return Result.Fail(ToErrors(result));
    }

    public async Task<string?> CreatePasswordResetTokenAsync(string email, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is null ? null : await userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<Result> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken ct = default)
    {
        var invalid = Error.Validation("Auth.InvalidResetToken", "The reset link is invalid or expired.");
        var user = await userManager.FindByEmailAsync(email);
        if (user is null) return invalid; // same answer → no user enumeration

        var result = await userManager.ResetPasswordAsync(user, token, newPassword);
        if (!result.Succeeded)
            return result.Errors.Any(e => e.Code == "InvalidToken") ? invalid : Result.Fail(ToErrors(result));

        await userManager.SetLockoutEndDateAsync(user, null);
        await RevokeAllRefreshTokensAsync(user.Id, ct);
        return Result.Ok();
    }

    // ---------------------------- Admin ----------------------------

    public async Task<PaginatedResult<CustomerDto>> GetCustomersAsync(int pageIndex, int pageSize, string? search, CancellationToken ct = default)
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(u => u.Email!.Contains(search) || u.DisplayName.Contains(search));

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(u => u.Email)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new CustomerDto(
                u.Id, u.Email!, u.DisplayName, u.UserName!, u.PhoneNumber,
                u.Address != null ? u.Address.City : null,
                u.Address != null ? u.Address.Country : null))
            .ToListAsync(ct);

        return new PaginatedResult<CustomerDto>(items, total, pageIndex, pageSize);
    }

    public async Task<Result> AssignRoleAsync(string email, string role, CancellationToken ct = default)
    {
        if (!await roleManager.RoleExistsAsync(role))
            return Error.NotFound("Role.NotFound", $"Role '{role}' does not exist.");

        var user = await userManager.FindByEmailAsync(email);
        if (user is null) return Error.NotFound("User.NotFound", "User was not found.");
        if (await userManager.IsInRoleAsync(user, role)) return Result.Ok();

        var result = await userManager.AddToRoleAsync(user, role);
        return result.Succeeded ? Result.Ok() : Result.Fail(ToErrors(result));
    }

    private static UserIdentity ToIdentity(ApplicationUser user) =>
        new(user.Id, user.Email!, user.DisplayName, user.UserName!);

    private static List<Error> ToErrors(IdentityResult result) =>
        result.Errors.Select(e => Error.Validation(e.Code, e.Description)).ToList();
}
