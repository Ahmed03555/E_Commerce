using System.Linq.Expressions;

namespace E_Commerce.Domain.Specifications;

/// <summary>
/// Describes a query (filter, includes, ordering, paging, tracking) without
/// depending on EF Core. The infrastructure turns it into SQL.
/// </summary>
public interface ISpecification<T>
{
    Expression<Func<T, bool>>? Criteria { get; }
    IReadOnlyList<Expression<Func<T, object>>> Includes { get; }
    IReadOnlyList<OrderExpression<T>> OrderExpressions { get; }

    int? Skip { get; }
    int? Take { get; }

    /// <summary>Read-only queries skip the change tracker (faster, less memory).</summary>
    bool AsNoTracking { get; }

    /// <summary>Split one big JOIN into several queries to avoid cartesian explosion.</summary>
    bool AsSplitQuery { get; }

    bool IgnoreQueryFilters { get; }
}

public sealed record OrderExpression<T>(Expression<Func<T, object>> KeySelector, bool Descending);
