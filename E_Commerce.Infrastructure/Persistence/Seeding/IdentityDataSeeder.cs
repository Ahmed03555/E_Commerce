using E_Commerce.Application.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace E_Commerce.Infrastructure.Persistence.Seeding;

/// <summary>Creates the roles and the first SuperAdmin (credentials from "SeedAdmin" config).</summary>
internal sealed class IdentityDataSeeder(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IConfiguration configuration,
    ILogger<IdentityDataSeeder> logger) : IDataSeeder
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var email = configuration["SeedAdmin:Email"] ?? "ahmed@gmail.com";
        if (await userManager.FindByEmailAsync(email) is not null) return;

        // No default password in code: it would be a public credential for every deployment.
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("SeedAdmin:Password is not set; no SuperAdmin was created.");
            return;
        }

        var admin = new ApplicationUser
        {
            DisplayName = configuration["SeedAdmin:DisplayName"] ?? "Ahmed Yasser",
            Email = email,
            UserName = configuration["SeedAdmin:UserName"] ?? "Ahmed",
            EmailConfirmed = true,
        };

        var result = await userManager.CreateAsync(admin, password);
        if (result.Succeeded)
        {
            await userManager.AddToRolesAsync(admin, [Roles.SuperAdmin, Roles.Admin]);
            logger.LogInformation("Seeded SuperAdmin {Email}", email);
        }
        else
        {
            logger.LogWarning("Could not seed SuperAdmin: {Errors}", string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }
}
