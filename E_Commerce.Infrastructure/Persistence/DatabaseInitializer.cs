using E_Commerce.Infrastructure.Identity;
using E_Commerce.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace E_Commerce.Infrastructure.Persistence;

/// <summary>
/// Applies migrations (or creates the schema when no migrations exist yet) and seeds data.
/// EF Core 9+ takes a migration LOCK, so several instances starting together are safe.
/// </summary>
internal sealed class DatabaseInitializer(
    StoreDbContext storeDb,
    StoreIdentityDbContext identityDb,
    CatalogDataSeeder catalogSeeder,
    IdentityDataSeeder identitySeeder,
    ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await MigrateAsync(storeDb, ct);
        await MigrateAsync(identityDb, ct);

        await identitySeeder.SeedAsync(ct);
        await catalogSeeder.SeedAsync(ct);
    }

    private async Task MigrateAsync(DbContext db, CancellationToken ct)
    {
        var name = db.GetType().Name;
        if (db.Database.GetMigrations().Any())
        {
            var pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
            if (pending.Count > 0)
            {
                logger.LogInformation("Applying {Count} migration(s) to {Context}", pending.Count, name);
                await db.Database.MigrateAsync(ct);
            }
        }
        else
        {
            // First run before "dotnet ef migrations add" → build the schema straight from the model.
            logger.LogWarning("{Context} has no migrations; creating the schema with EnsureCreated()", name);
            await db.Database.EnsureCreatedAsync(ct);
        }
    }
}
