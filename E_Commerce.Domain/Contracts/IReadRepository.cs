using System.Linq.Expressions;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Domain.Contracts;

/// <summary>
/// Read-side repository for query handlers.
/// <list type="bullet">
/// <item>Always AsNoTracking.</item>
/// <item>Projections (<paramref name="selector"/>) → SQL selects ONLY the needed columns and
/// navigation data is fetched in the same query (no N+1).</item>
/// <item>Every call uses its own pooled DbContext, so independent queries can run
/// in parallel with <c>Task.WhenAll</c>.</item>
/// </list>
/// </summary>
public interface IReadRepository<TEntity> where TEntity : class
{
    Task<IReadOnlyList<TResult>> ListAsync<TResult>(
        ISpecification<TEntity> spec,
        Expression<Func<TEntity, TResult>> selector,
        CancellationToken ct = default);

    Task<TResult?> FirstOrDefaultAsync<TResult>(
        ISpecification<TEntity> spec,
        Expression<Func<TEntity, TResult>> selector,
        CancellationToken ct = default);

    Task<int> CountAsync(ISpecification<TEntity> spec, CancellationToken ct = default);

    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default);
}
