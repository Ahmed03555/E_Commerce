using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;
using Microsoft.Extensions.Options;

namespace E_Commerce.Application.Behaviors;

/// <summary>
/// Caches successful results of queries that implement <see cref="ICacheableQuery"/>.
/// Key format: <c>{tag}:v{tagVersion}:{QueryName}:{queryKey}</c> → bumping the tag version
/// invalidates the whole group instantly on every app instance.
/// </summary>
internal sealed class QueryCachingBehavior<TRequest, TResponse>(
    ICacheService cache,
    IOptions<PerformanceSettings> options)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly string RequestName = typeof(TRequest).Name;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is not ICacheableQuery cacheable || !ResultFactory.IsGenericResult(typeof(TResponse)))
            return await next();

        var version = await cache.GetTagVersionAsync(cacheable.CacheTag, ct);
        var key = $"{cacheable.CacheTag}:v{version}:{RequestName}:{cacheable.CacheKey}";

        var cached = await ResultCache<TResponse>.GetAsync(cache, key, ct);
        if (cached is not null)
        {
            ApplicationDiagnostics.CacheHits.Add(1, new KeyValuePair<string, object?>("tag", cacheable.CacheTag));
            return cached;
        }

        // Single-flight: when a hot key expires, ONE request per instance queries the database and
        // the others wait for its result (otherwise hundreds of identical queries hit SQL at once).
        var gate = CacheLocks.For(key);
        await gate.WaitAsync(ct);
        try
        {
            cached = await ResultCache<TResponse>.GetAsync(cache, key, ct);
            if (cached is not null) return cached;

            ApplicationDiagnostics.CacheMisses.Add(1, new KeyValuePair<string, object?>("tag", cacheable.CacheTag));

            var response = await next();
            var ttl = cacheable.CacheDuration ?? TimeSpan.FromSeconds(options.Value.DefaultCacheSeconds);
            await ResultCache<TResponse>.SetAsync(cache, key, response, ttl, ct);
            return response;
        }
        finally
        {
            gate.Release();
        }
    }
}

/// <summary>Bridges the open TResponse (= Result&lt;T&gt;) to strongly typed cache calls.</summary>
internal static class ResultCache<TResponse>
{
    private static readonly Func<ICacheService, string, CancellationToken, Task<TResponse?>> Getter;
    private static readonly Func<ICacheService, string, TResponse, TimeSpan, CancellationToken, Task> Setter;

    static ResultCache()
    {
        var valueType = typeof(TResponse).GetGenericArguments()[0];

        Getter = typeof(ResultCacheImpl).GetMethod(nameof(ResultCacheImpl.GetAsync))!
            .MakeGenericMethod(valueType)
            .CreateDelegate<Func<ICacheService, string, CancellationToken, Task<TResponse?>>>();

        Setter = typeof(ResultCacheImpl).GetMethod(nameof(ResultCacheImpl.SetAsync))!
            .MakeGenericMethod(valueType)
            .CreateDelegate<Func<ICacheService, string, TResponse, TimeSpan, CancellationToken, Task>>();
    }

    public static Task<TResponse?> GetAsync(ICacheService cache, string key, CancellationToken ct) => Getter(cache, key, ct);

    public static Task SetAsync(ICacheService cache, string key, TResponse response, TimeSpan ttl, CancellationToken ct) =>
        Setter(cache, key, response, ttl, ct);
}

internal static class ResultCacheImpl
{
    public static async Task<Result<TValue>?> GetAsync<TValue>(ICacheService cache, string key, CancellationToken ct)
    {
        var envelope = await cache.GetAsync<CacheEnvelope<TValue>>(key, ct);
        return envelope is null ? null : Result<TValue>.Ok(envelope.Value);
    }

    public static Task SetAsync<TValue>(ICacheService cache, string key, Result<TValue> result, TimeSpan ttl, CancellationToken ct) =>
        result.IsSuccess
            ? cache.SetAsync(key, new CacheEnvelope<TValue>(result.Value), ttl, ct)
            : Task.CompletedTask; // never cache failures
}

/// <summary>Wrapper so "cached null / default value" can be told apart from "not cached".</summary>
internal sealed record CacheEnvelope<T>(T Value);

/// <summary>Fixed set of locks shared by all keys: bounded memory, nothing to clean up.</summary>
internal static class CacheLocks
{
    private static readonly SemaphoreSlim[] Stripes =
        Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public static SemaphoreSlim For(string key) => Stripes[(uint)key.GetHashCode() % (uint)Stripes.Length];
}
