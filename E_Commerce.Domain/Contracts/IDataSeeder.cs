namespace E_Commerce.Domain.Contracts;

/// <summary>Seeds initial data (catalog, roles, admin user...) on startup.</summary>
public interface IDataSeeder
{
    Task SeedAsync(CancellationToken ct = default);
}
