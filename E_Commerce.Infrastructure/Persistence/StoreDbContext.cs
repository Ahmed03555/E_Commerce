using E_Commerce.Domain.Entities.Administration;
using E_Commerce.Domain.Entities.Customers;
using E_Commerce.Domain.Entities.Inventory;
using E_Commerce.Domain.Entities.Invoices;
using E_Commerce.Domain.Entities.Marketing;
using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Entities.Payments;
using E_Commerce.Domain.Entities.Products;
using E_Commerce.Domain.Entities.Purchasing;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Persistence;

/// <summary>
/// Store database (catalog, sales, inventory, purchasing ...).
/// Registered as a POOLED context factory: contexts are recycled instead of being
/// allocated per request, and read queries can run in parallel on separate instances.
/// The constructor must only take options (requirement of DbContext pooling).
/// </summary>
public sealed class StoreDbContext(DbContextOptions<StoreDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductBrand> ProductBrands => Set<ProductBrand>();
    public DbSet<ProductType> ProductTypes => Set<ProductType>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<DeliveryMethod> DeliveryMethods => Set<DeliveryMethod>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Coupon> Coupons => Set<Coupon>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();

    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<BackupRecord> BackupRecords => Set<BackupRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(StoreDbContext).Assembly, t => t.Namespace?.EndsWith("Persistence.Configurations") == true);

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Sensible defaults → no accidental nvarchar(max) / decimal(18,2) surprises.
        builder.Properties<decimal>().HavePrecision(18, 2);
        builder.Properties<string>().HaveMaxLength(256);
    }
}
