using E_Commerce.Domain.Entities.Invoices;
using E_Commerce.Domain.Entities.Marketing;
using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Entities.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_Commerce.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.Property(o => o.Id).ValueGeneratedNever(); // Guid v7 generated in the domain

        builder.Property(o => o.BuyerEmail).IsRequired().HasMaxLength(256).IsUnicode(false);
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(30).IsUnicode(false)
            .IsConcurrencyToken(); // two parallel cancels/refunds can't both release stock
        builder.Property(o => o.PaymentMethod).HasConversion<string>().HasMaxLength(30).IsUnicode(false);
        builder.Property(o => o.PaymentIntentId).HasMaxLength(100).IsUnicode(false);
        builder.Property(o => o.CouponCode).HasMaxLength(50);
        builder.Property(o => o.TrackingNumber).HasMaxLength(100);
        builder.Property(o => o.CancellationReason).HasMaxLength(250);
        builder.Ignore(o => o.Total);
        builder.Ignore(o => o.IsPaid);

        builder.OwnsOne(o => o.ShipToAddress, a =>
        {
            a.Property(x => x.FirstName).HasMaxLength(50).HasColumnName("ShipFirstName");
            a.Property(x => x.LastName).HasMaxLength(50).HasColumnName("ShipLastName");
            a.Property(x => x.Street).HasMaxLength(150).HasColumnName("ShipStreet");
            a.Property(x => x.City).HasMaxLength(50).HasColumnName("ShipCity");
            a.Property(x => x.Country).HasMaxLength(50).HasColumnName("ShipCountry");
        });
        builder.Navigation(o => o.ShipToAddress).IsRequired();

        builder.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(o => o.DeliveryMethod).WithMany().HasForeignKey(o => o.DeliveryMethodId).OnDelete(DeleteBehavior.Restrict);

        // ---------------- Indexes ----------------
        builder.HasIndex(o => new { o.BuyerEmail, o.OrderDate }).IsDescending(false, true); // "my orders" newest first
        builder.HasIndex(o => new { o.Status, o.OrderDate });                                // admin filters + dashboard
        builder.HasIndex(o => o.OrderDate);                                                  // date-range reports
        builder.HasIndex(o => o.PaymentIntentId).IsUnique().HasFilter("[PaymentIntentId] IS NOT NULL"); // webhooks
    }
}

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");
        builder.OwnsOne(i => i.ItemOrdered, o =>
        {
            o.Property(x => x.ProductId).HasColumnName("ProductId");
            o.Property(x => x.ProductName).HasMaxLength(100).HasColumnName("ProductName");
            o.Property(x => x.PictureUrl).HasMaxLength(180).HasColumnName("PictureUrl");
            o.HasIndex(x => x.ProductId); // "top products" report
        });
        builder.Navigation(i => i.ItemOrdered).IsRequired();
    }
}

internal sealed class DeliveryMethodConfiguration : IEntityTypeConfiguration<DeliveryMethod>
{
    public void Configure(EntityTypeBuilder<DeliveryMethod> builder)
    {
        builder.ToTable("DeliveryMethods");
        builder.Property(d => d.ShortName).IsRequired().HasMaxLength(50);
        builder.Property(d => d.Description).IsRequired().HasMaxLength(100);
        builder.Property(d => d.DeliveryTime).IsRequired().HasMaxLength(50);
    }
}

internal sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("PaymentTransactions");
        builder.Property(p => p.Provider).HasMaxLength(30).IsUnicode(false);
        builder.Property(p => p.ProviderReference).HasMaxLength(100).IsUnicode(false);
        builder.Property(p => p.Currency).HasMaxLength(3).IsUnicode(false);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(30).IsUnicode(false);
        builder.Property(p => p.FailureReason).HasMaxLength(500);

        builder.HasOne<Order>().WithMany().HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(p => p.OrderId);
        builder.HasIndex(p => p.ProviderReference);
    }
}

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.Property(i => i.InvoiceNumber).IsRequired().HasMaxLength(30).IsUnicode(false);
        builder.Property(i => i.CustomerEmail).IsRequired().HasMaxLength(256);
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(20).IsUnicode(false);

        builder.HasOne<Order>().WithMany().HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(i => i.InvoiceNumber).IsUnique();
        builder.HasIndex(i => i.OrderId).IsUnique(); // one invoice per order (idempotent webhooks)
        builder.HasIndex(i => new { i.CustomerEmail, i.IssuedAt });
    }
}

internal sealed class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.ToTable("Coupons");
        builder.Property(c => c.Code).IsRequired().HasMaxLength(50);
        builder.Property(c => c.DiscountType).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        builder.HasIndex(c => c.Code).IsUnique();
    }
}
