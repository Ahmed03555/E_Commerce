using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Contracts;

/// <summary>Coordinates repositories that share one DbContext / one transaction.</summary>
public interface IUnitOfWork
{
    IRepository<TEntity, TKey> Repository<TEntity, TKey>() where TEntity : BaseEntity<TKey>;

    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>
    /// Runs <paramref name="operation"/> inside a DB transaction (respecting the
    /// retry execution strategy). Commits only when the returned result is successful.
    /// </summary>
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken ct = default) where TResult : Result;
}
