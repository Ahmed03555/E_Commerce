using System.Linq.Expressions;

namespace E_Commerce.Domain.Specifications;

/// <summary>Base class with a small fluent API for building specifications.</summary>
public abstract class Specification<T> : ISpecification<T>
{
    private readonly List<Expression<Func<T, object>>> _includes = [];
    private readonly List<OrderExpression<T>> _orderExpressions = [];

    protected Specification(Expression<Func<T, bool>>? criteria = null) => Criteria = criteria;

    public Expression<Func<T, bool>>? Criteria { get; private set; }
    public IReadOnlyList<Expression<Func<T, object>>> Includes => _includes;
    public IReadOnlyList<OrderExpression<T>> OrderExpressions => _orderExpressions;
    public int? Skip { get; private set; }
    public int? Take { get; private set; }
    public bool AsNoTracking { get; private set; } = true;
    public bool AsSplitQuery { get; private set; }
    public bool IgnoreQueryFilters { get; private set; }

    protected void Where(Expression<Func<T, bool>> criteria) => Criteria = criteria;

    /// <summary>Adds a filter with AND (used to build dynamic filters).</summary>
    protected void And(Expression<Func<T, bool>> criteria) =>
        Criteria = Criteria is null ? criteria : Criteria.AndAlso(criteria);
    protected void AddInclude(Expression<Func<T, object>> include) => _includes.Add(include);
    protected void AddOrderBy(Expression<Func<T, object>> key) => _orderExpressions.Add(new(key, false));
    protected void AddOrderByDescending(Expression<Func<T, object>> key) => _orderExpressions.Add(new(key, true));

    /// <summary>1-based page index.</summary>
    protected void ApplyPaging(int pageIndex, int pageSize)
    {
        pageIndex = Math.Max(1, pageIndex);
        Skip = (pageIndex - 1) * pageSize;
        Take = pageSize;
    }

    protected void ApplyTake(int take) => Take = take;
    protected void EnableTracking() => AsNoTracking = false;
    protected void UseSplitQuery() => AsSplitQuery = true;
    protected void IncludeSoftDeleted() => IgnoreQueryFilters = true;
}
