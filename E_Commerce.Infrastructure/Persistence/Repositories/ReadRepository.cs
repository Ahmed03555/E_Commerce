using System.Linq.Expressions;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Specifications;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Persistence.Repositories;

/// <summary>
/// Query side. Every call rents its own context from the POOL and returns it right away:
/// • queries can run in parallel (Task.WhenAll) without "a second operation was started" errors,
/// • AsNoTracking + projection → only the selected columns travel over the wire.
/// </summary>
internal sealed class ReadRepository<T>(IDbContextFactory<StoreDbContext> factory) : IReadRepository<T> where T : class
{
    public async Task<IReadOnlyList<TResult>> ListAsync<TResult>(
        ISpecification<T> spec, Expression<Func<T, TResult>> selector, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await SpecificationEvaluator.Apply(db.Set<T>().AsNoTracking(), spec).Select(selector).ToListAsync(ct);
    }

    public async Task<TResult?> FirstOrDefaultAsync<TResult>(
        ISpecification<T> spec, Expression<Func<T, TResult>> selector, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await SpecificationEvaluator.Apply(db.Set<T>().AsNoTracking(), spec).Select(selector).FirstOrDefaultAsync(ct);
    }

    public async Task<int> CountAsync(ISpecification<T> spec, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await SpecificationEvaluator.Apply(db.Set<T>().AsNoTracking(), spec, forCount: true).CountAsync(ct);
    }

    public async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Set<T>().AsNoTracking().AnyAsync(predicate, ct);
    }
}
