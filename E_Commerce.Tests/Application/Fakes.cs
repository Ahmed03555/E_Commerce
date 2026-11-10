using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Text.Json;
using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Tests.Application;

/// <summary>In-memory read repository: applies specs with LINQ-to-Objects and counts calls.</summary>
internal sealed class FakeReadRepository<T>(IEnumerable<T> data) : IReadRepository<T> where T : class
{
    public int Calls { get; private set; }

    private IQueryable<T> Query(ISpecification<T> spec, bool forCount = false)
    {
        Calls++;
        var query = data.AsQueryable();
        if (spec.Criteria is not null) query = query.Where(spec.Criteria);
        if (forCount) return query;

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

    public Task<IReadOnlyList<TResult>> ListAsync<TResult>(ISpecification<T> spec, Expression<Func<T, TResult>> selector, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<TResult>>(Query(spec).Select(selector).ToList());

    public Task<TResult?> FirstOrDefaultAsync<TResult>(ISpecification<T> spec, Expression<Func<T, TResult>> selector, CancellationToken ct = default) =>
        Task.FromResult<TResult?>(Query(spec).Select(selector).FirstOrDefault());

    public Task<int> CountAsync(ISpecification<T> spec, CancellationToken ct = default) =>
        Task.FromResult(Query(spec, forCount: true).Count());

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
    {
        Calls++;
        return Task.FromResult(data.AsQueryable().Any(predicate));
    }
}

/// <summary>JSON round-trips like Redis would, so serialization problems surface in tests.</summary>
internal sealed class FakeCacheService : ICacheService
{
    private readonly ConcurrentDictionary<string, string> _values = new();
    private readonly ConcurrentDictionary<string, long> _versions = new();
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task<T?> GetAsync<T>(string key, CancellationToken ct = default) =>
        Task.FromResult(_values.TryGetValue(key, out var json) ? JsonSerializer.Deserialize<T>(json, Json) : default);

    public Task SetAsync<T>(string key, T value, TimeSpan timeToLive, CancellationToken ct = default)
    {
        _values[key] = JsonSerializer.Serialize(value, Json);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken ct = default)
    {
        _values.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public Task<long> GetTagVersionAsync(string tag, CancellationToken ct = default) =>
        Task.FromResult(_versions.GetOrAdd(tag, 0));

    public Task InvalidateTagAsync(string tag, CancellationToken ct = default)
    {
        _versions.AddOrUpdate(tag, 1, (_, v) => v + 1);
        return Task.CompletedTask;
    }
}
