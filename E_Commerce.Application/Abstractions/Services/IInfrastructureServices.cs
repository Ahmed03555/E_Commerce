using System.Linq.Expressions;

namespace E_Commerce.Application.Abstractions.Services;

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default);
}

/// <summary>Background job queue (Hangfire). Slow work never blocks an HTTP request.</summary>
public interface IBackgroundJobService
{
    string Enqueue<TJob>(Expression<Func<TJob, Task>> job);
    string Schedule<TJob>(Expression<Func<TJob, Task>> job, TimeSpan delay);
}

/// <summary>Stores uploaded files (local disk / shared volume; swap for S3/Azure Blob easily).</summary>
public interface IFileStorage
{
    /// <returns>Relative path, e.g. <c>Images/Products/abc.jpg</c>.</returns>
    Task<string> SaveAsync(Stream content, string fileName, string folder, CancellationToken ct = default);

    Task DeleteAsync(string relativePath, CancellationToken ct = default);
}

/// <summary>
/// Atomic stock updates executed directly in SQL
/// (<c>UPDATE ... SET Stock = Stock - @q WHERE Id = @id AND Stock &gt;= @q</c>)
/// so two parallel checkouts can never oversell the same item.
/// Runs inside the current Unit-of-Work transaction.
/// </summary>
public interface IInventoryService
{
    Task<bool> TryDecreaseStockAsync(int productId, int quantity, CancellationToken ct = default);
    Task IncreaseStockAsync(int productId, int quantity, CancellationToken ct = default);
}
