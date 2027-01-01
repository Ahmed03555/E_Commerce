using E_Commerce.Domain.Entities.Administration;
using E_Commerce.Domain.Entities.Customers;
using E_Commerce.Domain.Entities.Inventory;
using E_Commerce.Domain.Entities.Products;
using E_Commerce.Domain.Entities.Purchasing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_Commerce.Infrastructure.Persistence.Configurations;

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovements");
        builder.Property(m => m.Type).HasConversion<string>().HasMaxLength(30).IsUnicode(false);
        builder.Property(m => m.Reference).HasMaxLength(100);
        builder.Property(m => m.Note).HasMaxLength(250);

        builder.HasOne<Product>().WithMany().HasForeignKey(m => m.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(m => new { m.ProductId, m.CreatedAt }); // product stock history
        builder.HasIndex(m => m.CreatedAt);
    }
}

internal sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");
        builder.Property(s => s.Name).IsRequired().HasMaxLength(150);
        builder.Property(s => s.ContactName).HasMaxLength(100);
        builder.Property(s => s.Phone).HasMaxLength(30);
        builder.Property(s => s.Address).HasMaxLength(300);
        builder.HasIndex(s => s.Name).IsUnique();
    }
}

internal sealed class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.ToTable("PurchaseOrders");
        builder.Property(po => po.Status).HasConversion<string>().HasMaxLength(20).IsUnicode(false)
            .IsConcurrencyToken(); // a purchase order can only be received once
        builder.Property(po => po.Notes).HasMaxLength(500);
        builder.Ignore(po => po.TotalCost);

        builder.HasOne(po => po.Supplier).WithMany().HasForeignKey(po => po.SupplierId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(po => po.Items).WithOne().HasForeignKey(i => i.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(po => new { po.SupplierId, po.Status });
        builder.HasIndex(po => po.Status);
    }
}

internal sealed class PurchaseOrderItemConfiguration : IEntityTypeConfiguration<PurchaseOrderItem>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderItem> builder)
    {
        builder.ToTable("PurchaseOrderItems");
        builder.Property(i => i.ProductName).IsRequired().HasMaxLength(100);
        builder.HasOne<Product>().WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class WishlistItemConfiguration : IEntityTypeConfiguration<WishlistItem>
{
    public void Configure(EntityTypeBuilder<WishlistItem> builder)
    {
        builder.ToTable("WishlistItems");
        builder.Property(w => w.UserEmail).IsRequired().HasMaxLength(256);
        builder.HasOne(w => w.Product).WithMany().HasForeignKey(w => w.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(w => new { w.UserEmail, w.ProductId }).IsUnique();
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.Property(a => a.EntityName).IsRequired().HasMaxLength(100);
        builder.Property(a => a.EntityId).IsRequired().HasMaxLength(100);
        builder.Property(a => a.Action).IsRequired().HasMaxLength(20);
        builder.Property(a => a.Changes).HasColumnType("nvarchar(max)"); // JSON diff
        builder.HasIndex(a => new { a.EntityName, a.EntityId });
        builder.HasIndex(a => a.Timestamp);
    }
}

internal sealed class BackupRecordConfiguration : IEntityTypeConfiguration<BackupRecord>
{
    public void Configure(EntityTypeBuilder<BackupRecord> builder)
    {
        builder.ToTable("BackupRecords");
        builder.Property(b => b.DatabaseName).IsRequired().HasMaxLength(128);
        builder.Property(b => b.FilePath).IsRequired().HasMaxLength(400);
        builder.Property(b => b.Error).HasColumnType("nvarchar(max)");
        builder.HasIndex(b => b.CreatedAt);
    }
}
