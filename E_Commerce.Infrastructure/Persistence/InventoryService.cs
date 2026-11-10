using E_Commerce.Application.Abstractions.Services;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Persistence;

/// <summary>
/// Stock changes as single atomic SQL statements (no read-modify-write race):
/// <c>UPDATE Products SET StockQuantity = StockQuantity - @q WHERE Id = @id AND StockQuantity &gt;= @q</c>.
/// Uses the scoped request context, so it joins the Unit-of-Work transaction.
/// </summary>
internal sealed class InventoryService(StoreDbContext db) : IInventoryService
{
    public async Task<bool> TryDecreaseStockAsync(int productId, int quantity, CancellationToken ct = default)
    {
        var affected = await db.Products
            .Where(p => p.Id == productId && p.StockQuantity >= quantity)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity - quantity), ct);

        return affected == 1;
    }

    public Task IncreaseStockAsync(int productId, int quantity, CancellationToken ct = default) =>
        db.Products
            .IgnoreQueryFilters() // even soft-deleted products get their stock back
            .Where(p => p.Id == productId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity + quantity), ct);
}
