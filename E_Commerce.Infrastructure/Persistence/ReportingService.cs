using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Features.Reports;
using E_Commerce.Domain.Entities.Orders;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Persistence;

/// <summary>
/// Dashboard aggregates. The 8 queries are independent, so each runs on its own pooled
/// context IN PARALLEL: total time ≈ the slowest query instead of the sum of all of them.
/// All aggregation (SUM / COUNT / GROUP BY) happens in SQL; only small results come back.
/// </summary>
internal sealed class ReportingService(IDbContextFactory<StoreDbContext> factory) : IReportingService
{
    // Explicit OR instead of array.Contains → trivially translatable with the enum→string converter.
    private static readonly System.Linq.Expressions.Expression<Func<Order, bool>> IsPaid = o =>
        o.Status == OrderStatus.PaymentReceived || o.Status == OrderStatus.Processing ||
        o.Status == OrderStatus.Shipped || o.Status == OrderStatus.Delivered;

    public async Task<DashboardDto> GetDashboardAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        IQueryable<Order> Paid(StoreDbContext db) =>
            db.Orders.AsNoTracking().Where(o => o.OrderDate >= from && o.OrderDate <= to).Where(IsPaid);

        var revenueTask = Run(db => Paid(db).SumAsync(o => o.SubTotal - o.Discount + o.ShippingPrice, ct), ct);
        var countTask = Run(db => Paid(db).CountAsync(ct), ct);

        var byStatusTask = Run(db => db.Orders.AsNoTracking()
            .Where(o => o.OrderDate >= from && o.OrderDate <= to)
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct), ct);

        var topProductsTask = Run(db => Paid(db)
            .SelectMany(o => o.Items)
            .GroupBy(i => new { i.ItemOrdered.ProductId, i.ItemOrdered.ProductName })
            .Select(g => new
            {
                g.Key.ProductId,
                g.Key.ProductName,
                Quantity = g.Sum(i => i.Quantity),
                Revenue = g.Sum(i => i.Price * i.Quantity),
            })
            .OrderByDescending(x => x.Quantity)
            .Take(10)
            .ToListAsync(ct), ct);

        var dailyTask = Run(db => Paid(db)
            .GroupBy(o => o.OrderDate.Date)
            .Select(g => new { Day = g.Key, Orders = g.Count(), Revenue = g.Sum(o => o.SubTotal - o.Discount + o.ShippingPrice) })
            .OrderBy(x => x.Day)
            .ToListAsync(ct), ct);

        var lowStockTask = Run(db => db.Products.AsNoTracking().CountAsync(p => p.IsActive && p.StockQuantity <= p.ReorderLevel, ct), ct);
        var activeTask = Run(db => db.Products.AsNoTracking().CountAsync(p => p.IsActive, ct), ct);
        var inventoryValueTask = Run(db => db.Products.AsNoTracking().Where(p => p.IsActive).SumAsync(p => p.Price * p.StockQuantity, ct), ct);

        await Task.WhenAll(revenueTask, countTask, byStatusTask, topProductsTask, dailyTask, lowStockTask, activeTask, inventoryValueTask);

        var revenue = revenueTask.Result;
        var count = countTask.Result;

        return new DashboardDto(
            from,
            to,
            revenue,
            count,
            count == 0 ? 0 : Math.Round(revenue / count, 2),
            byStatusTask.Result.ToDictionary(x => x.Status.ToString(), x => x.Count),
            topProductsTask.Result.Select(x => new TopProductDto(x.ProductId, x.ProductName, x.Quantity, x.Revenue)).ToList(),
            dailyTask.Result.Select(x => new DailySalesDto(DateOnly.FromDateTime(x.Day), x.Orders, x.Revenue)).ToList(),
            lowStockTask.Result,
            activeTask.Result,
            inventoryValueTask.Result);
    }

    private async Task<T> Run<T>(Func<StoreDbContext, Task<T>> query, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await query(db);
    }
}
