using System.Linq.Expressions;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Application.Common;

/// <summary>Spec with no filter (optionally ordered) – e.g. "all brands ordered by name".</summary>
internal sealed class AllSpecification<T> : Specification<T> where T : class
{
    public AllSpecification() { }

    public AllSpecification(Expression<Func<T, object>> orderBy) => AddOrderBy(orderBy);
}
