using System.Linq.Expressions;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Specifications;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Persistence.Repositories;

/// <summary>Command side: works on the scoped (request) DbContext shared through the Unit of Work.</summary>
internal sealed class Repository<TEntity, TKey>(StoreDbContext db) : IRepository<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
{
    private readonly DbSet<TEntity> _set = db.Set<TEntity>();

    public void Add(TEntity entity) => _set.Add(entity);
    public void AddRange(IEnumerable<TEntity> entities) => _set.AddRange(entities);
    public void Update(TEntity entity) => _set.Update(entity);
    public void Remove(TEntity entity) => _set.Remove(entity);

    public async Task<TEntity?> GetByIdAsync(TKey id, CancellationToken ct = default) =>
        await _set.FindAsync([id], ct);

    public Task<TEntity?> FirstOrDefaultAsync(ISpecification<TEntity> spec, CancellationToken ct = default) =>
        SpecificationEvaluator.Apply(_set, spec).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<TEntity>> ListAsync(ISpecification<TEntity> spec, CancellationToken ct = default) =>
        await SpecificationEvaluator.Apply(_set, spec).ToListAsync(ct);

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default) =>
        _set.AnyAsync(predicate, ct);
}
