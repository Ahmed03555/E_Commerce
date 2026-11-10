using E_Commerce.Domain.Specifications;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Persistence.Repositories;

/// <summary>Translates an <see cref="ISpecification{T}"/> into an EF Core IQueryable.</summary>
internal static class SpecificationEvaluator
{
    public static IQueryable<T> Apply<T>(IQueryable<T> query, ISpecification<T> spec, bool forCount = false) where T : class
    {
        if (spec.IgnoreQueryFilters) query = query.IgnoreQueryFilters();
        if (spec.AsNoTracking) query = query.AsNoTracking();
        if (spec.Criteria is not null) query = query.Where(spec.Criteria);

        // COUNT(*) never needs includes, ordering or paging.
        if (forCount) return query;

        query = spec.Includes.Aggregate(query, (current, include) => current.Include(include));
        if (spec.AsSplitQuery) query = query.AsSplitQuery();

        if (spec.OrderExpressions.Count > 0)
        {
            var first = spec.OrderExpressions[0];
            var ordered = first.Descending ? query.OrderByDescending(first.KeySelector) : query.OrderBy(first.KeySelector);

            foreach (var next in spec.OrderExpressions.Skip(1))
                ordered = next.Descending ? ordered.ThenByDescending(next.KeySelector) : ordered.ThenBy(next.KeySelector);

            query = ordered;
        }

        if (spec.Skip is { } skip) query = query.Skip(skip);
        if (spec.Take is { } take) query = query.Take(take);

        return query;
    }
}
