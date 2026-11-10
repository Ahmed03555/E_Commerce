using E_Commerce.Domain.Entities.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_Commerce.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.Property(p => p.Name).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Description).IsRequired().HasMaxLength(580);
        builder.Property(p => p.PictureUrl).IsRequired().HasMaxLength(180);
        builder.Property(p => p.Sku).HasMaxLength(50);
        builder.Property(p => p.CreatedBy).HasMaxLength(256);
        builder.Property(p => p.UpdatedBy).HasMaxLength(256);
        builder.Ignore(p => p.IsLowStock);

        // Optimistic concurrency: two admins / a checkout editing the same product can't overwrite each other.
        builder.Property<byte[]>("RowVersion").IsRowVersion();

        builder.HasOne(p => p.ProductBrand).WithMany().HasForeignKey(p => p.BrandId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.ProductType).WithMany().HasForeignKey(p => p.TypeId).OnDelete(DeleteBehavior.Restrict);

        // Soft-deleted products disappear from every query automatically.
        builder.HasQueryFilter(p => !p.IsDeleted);

        // ---------------- Indexes ----------------
        // Autocomplete "Name LIKE 'abc%'" → index seek; INCLUDE avoids key lookups for the suggestion payload.
        builder.HasIndex(p => p.Name).IncludeProperties(p => new { p.PictureUrl, p.Price, p.IsActive });

        // Catalog filters (type / brand) + price sort, covering the list columns.
        builder.HasIndex(p => new { p.TypeId, p.BrandId, p.Price })
            .IncludeProperties(p => new { p.Name, p.PictureUrl, p.StockQuantity, p.IsActive });

        builder.HasIndex(p => new { p.IsActive, p.Price });
        builder.HasIndex(p => p.Sku).IsUnique().HasFilter("[Sku] IS NOT NULL");

        // Low-stock report.
        builder.HasIndex(p => new { p.IsActive, p.StockQuantity });
    }
}

internal sealed class ProductBrandConfiguration : IEntityTypeConfiguration<ProductBrand>
{
    public void Configure(EntityTypeBuilder<ProductBrand> builder)
    {
        builder.ToTable("ProductBrands");
        builder.Property(b => b.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(b => b.Name).IsUnique();
    }
}

internal sealed class ProductTypeConfiguration : IEntityTypeConfiguration<ProductType>
{
    public void Configure(EntityTypeBuilder<ProductType> builder)
    {
        builder.ToTable("ProductTypes");
        builder.Property(t => t.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(t => t.Name).IsUnique();
    }
}

internal sealed class ProductReviewConfiguration : IEntityTypeConfiguration<ProductReview>
{
    public void Configure(EntityTypeBuilder<ProductReview> builder)
    {
        builder.ToTable("ProductReviews");
        builder.Property(r => r.UserEmail).IsRequired().HasMaxLength(256);
        builder.Property(r => r.DisplayName).IsRequired().HasMaxLength(100);
        builder.Property(r => r.Comment).HasMaxLength(1000);
        builder.ToTable(t => t.HasCheckConstraint("CK_ProductReviews_Rating", "[Rating] BETWEEN 1 AND 5"));

        builder.HasOne<Product>().WithMany().HasForeignKey(r => r.ProductId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => new { r.ProductId, r.UserEmail }).IsUnique(); // one review per user per product
        builder.HasIndex(r => new { r.ProductId, r.CreatedAt });            // paged reviews, newest first
    }
}
