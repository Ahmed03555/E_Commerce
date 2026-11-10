using E_Commerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace E_Commerce.Infrastructure.Persistence;

// Used ONLY by "dotnet ef migrations add ..." so the tools don't have to boot the whole API
// (Redis, Hangfire, ...). Override the connection with the EF_CONNECTION environment variable.

public sealed class StoreDbContextDesignTimeFactory : IDesignTimeDbContextFactory<StoreDbContext>
{
    public StoreDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<StoreDbContext>()
        .UseSqlServer(Environment.GetEnvironmentVariable("EF_CONNECTION")
                      ?? "Server=.;Database=StoreDb_E_Commerce;Trusted_Connection=true;TrustServerCertificate=true;")
        .Options);
}

public sealed class IdentityDbContextDesignTimeFactory : IDesignTimeDbContextFactory<StoreIdentityDbContext>
{
    public StoreIdentityDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<StoreIdentityDbContext>()
        .UseSqlServer(Environment.GetEnvironmentVariable("EF_IDENTITY_CONNECTION")
                      ?? "Server=.;Database=Identity_E_Commerce;Trusted_Connection=true;TrustServerCertificate=true;")
        .Options);
}
