using System.Linq.Expressions;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Domain.Contracts;

/// <summary>
/// Write-side repository (tracked entities, used by command handlers through the Unit of Work).
/// </summary>
public interface IRepository<TEntity, TKey> where TEntity : BaseEntity<TKey>
{
    void Add(TEntity entity);
    void AddRange(IEnumerable<TEntity> entities);
    void Update(TEntity entity);
    void Remove(TEntity entity);

    Task<TEntity?> GetByIdAsync(TKey id, CancellationToken ct = default);
    Task<TEntity?> FirstOrDefaultAsync(ISpecification<TEntity> spec, CancellationToken ct = default);
    Task<IReadOnlyList<TEntity>> ListAsync(ISpecification<TEntity> spec, CancellationToken ct = default);
    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default);
}
