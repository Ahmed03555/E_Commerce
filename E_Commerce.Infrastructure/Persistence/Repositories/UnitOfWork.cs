using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Persistence.Repositories;

internal sealed class UnitOfWork(StoreDbContext db) : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = [];

    public IRepository<TEntity, TKey> Repository<TEntity, TKey>() where TEntity : BaseEntity<TKey>
    {
        if (_repositories.TryGetValue(typeof(TEntity), out var existing))
            return (IRepository<TEntity, TKey>)existing;

        var repository = new Repository<TEntity, TKey>(db);
        _repositories[typeof(TEntity)] = repository;
        return repository;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation, CancellationToken ct = default) where TResult : Result
    {
        // Already inside a transaction → just join it.
        if (db.Database.CurrentTransaction is not null)
            return await operation(ct);

        // With EnableRetryOnFailure, user transactions MUST run through the execution strategy
        // so the whole unit is retried on a transient SQL error (deadlock victim, failover ...).
        var strategy = db.Database.CreateExecutionStrategy();
        var trackedBefore = db.ChangeTracker.Entries().Select(e => e.Entity).ToHashSet(ReferenceEqualityComparer.Instance);
        var attempt = 0;

        return await strategy.ExecuteAsync(async () =>
        {
            if (attempt++ > 0)
            {
                // Retrying: forget entities ADDED by the failed attempt so they aren't inserted twice.
                foreach (var entry in db.ChangeTracker.Entries()
                             .Where(e => e.State == EntityState.Added && !trackedBefore.Contains(e.Entity)).ToList())
                    entry.State = EntityState.Detached;
            }

            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var result = await operation(ct);

            if (result.IsSuccess) await transaction.CommitAsync(ct);
            else await transaction.RollbackAsync(ct);

            return result;
        });
    }
}
