using System.Text.Json;
using System.Text.Json.Serialization;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Inventory;
using E_Commerce.Domain.Entities.Marketing;
using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Entities.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace E_Commerce.Infrastructure.Persistence.Seeding;

/// <summary>
/// Seeds brands, types, products (+ opening stock movements), delivery methods and coupons
/// from JSON files, each table only if it is empty. Products reference brands/types BY NAME,
/// so no hard-coded identity values (the old seeder inserted explicit ids → IDENTITY_INSERT errors).
/// </summary>
internal sealed class CatalogDataSeeder(StoreDbContext db, ILogger<CatalogDataSeeder> logger) : IDataSeeder
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private sealed record ProductSeed(
        string Name, string Description, string PictureUrl, decimal Price, string Brand, string Type,
        string? Sku, int Stock, int ReorderLevel);

    private sealed record NameSeed(string Name);

    public async Task SeedAsync(CancellationToken ct = default)
    {
        var root = Path.Combine(AppContext.BaseDirectory, "Persistence", "Seeding", "SeedData");

        if (!await db.ProductBrands.AnyAsync(ct))
            db.ProductBrands.AddRange((await Read<NameSeed>(root, "brands.json", ct)).Select(b => new ProductBrand { Name = b.Name }));

        if (!await db.ProductTypes.AnyAsync(ct))
            db.ProductTypes.AddRange((await Read<NameSeed>(root, "types.json", ct)).Select(t => new ProductType { Name = t.Name }));

        if (!await db.DeliveryMethods.AnyAsync(ct))
            db.DeliveryMethods.AddRange(await Read<DeliveryMethod>(root, "delivery.json", ct));

        if (!await db.Coupons.AnyAsync(ct))
            db.Coupons.AddRange(await Read<Coupon>(root, "coupons.json", ct));

        await db.SaveChangesAsync(ct);

        if (!await db.Products.IgnoreQueryFilters().AnyAsync(ct))
            await SeedProductsAsync(root, ct);
    }

    private async Task SeedProductsAsync(string root, CancellationToken ct)
    {
        var brands = await db.ProductBrands.ToDictionaryAsync(b => b.Name, b => b.Id, ct);
        var types = await db.ProductTypes.ToDictionaryAsync(t => t.Name, t => t.Id, ct);

        var products = new List<Product>();
        foreach (var seed in await Read<ProductSeed>(root, "products.json", ct))
        {
            if (!brands.TryGetValue(seed.Brand, out var brandId) || !types.TryGetValue(seed.Type, out var typeId))
            {
                logger.LogWarning("Skipping seed product {Name}: unknown brand/type", seed.Name);
                continue;
            }

            var product = new Product
            {
                Name = seed.Name,
                Description = seed.Description,
                PictureUrl = seed.PictureUrl,
                Price = seed.Price,
                BrandId = brandId,
                TypeId = typeId,
                Sku = seed.Sku,
                ReorderLevel = seed.ReorderLevel,
            };
            product.SetInitialStock(seed.Stock);
            products.Add(product);
        }

        db.Products.AddRange(products);
        await db.SaveChangesAsync(ct);

        db.StockMovements.AddRange(products.Select(p => new StockMovement
        {
            ProductId = p.Id,
            Quantity = p.StockQuantity,
            Type = StockMovementType.InitialStock,
            Note = "Seed data",
            CreatedBy = "seed",
            CreatedAt = DateTimeOffset.UtcNow,
        }));
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Seeded {Count} products", products.Count);
    }

    private async Task<List<T>> Read<T>(string root, string file, CancellationToken ct)
    {
        var path = Path.Combine(root, file);
        if (!File.Exists(path))
        {
            logger.LogWarning("Seed file not found: {Path}", path);
            return [];
        }

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<T>>(stream, Json, ct) ?? [];
    }
}
