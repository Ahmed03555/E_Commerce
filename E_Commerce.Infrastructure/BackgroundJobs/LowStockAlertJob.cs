using System.Net;
using System.Text;
using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;
using E_Commerce.Domain.Specifications;
using Microsoft.Extensions.Options;

namespace E_Commerce.Infrastructure.BackgroundJobs;

/// <summary>Daily e-mail to the admin listing products at / below their reorder level.</summary>
internal sealed class LowStockAlertJob(
    IReadRepository<Product> products,
    IEmailSender email,
    IOptions<NotificationSettings> options) : ILowStockAlertJob
{
    private sealed class LowStock : Specification<Product>
    {
        public LowStock() : base(p => p.IsActive && p.StockQuantity <= p.ReorderLevel)
        {
            AddOrderBy(p => p.StockQuantity);
            ApplyTake(100);
        }
    }

    public async Task RunAsync()
    {
        var items = await products.ListAsync(new LowStock(), p => new { p.Name, p.Sku, p.StockQuantity, p.ReorderLevel });
        if (items.Count == 0) return;

        var rows = new StringBuilder();
        foreach (var item in items)
            rows.Append($"<tr><td>{WebUtility.HtmlEncode(item.Name)}</td><td>{item.Sku}</td><td>{item.StockQuantity}</td><td>{item.ReorderLevel}</td></tr>");

        await email.SendAsync(options.Value.AdminEmail, $"Low stock: {items.Count} product(s)",
            $"<table border='1'><tr><th>Product</th><th>SKU</th><th>Stock</th><th>Reorder level</th></tr>{rows}</table>");
    }
}
