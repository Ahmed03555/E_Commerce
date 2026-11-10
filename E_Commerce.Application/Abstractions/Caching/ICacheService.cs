namespace E_Commerce.Application.Abstractions.Caching;

/// <summary>
/// Two-level cache (in-memory L1 + Redis L2). Implementations must never throw
/// because of a cache outage: a broken cache only makes the app slower, not broken.
/// </summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);

    Task SetAsync<T>(string key, T value, TimeSpan timeToLive, CancellationToken ct = default);

    Task RemoveAsync(string key, CancellationToken ct = default);

    /// <summary>Current version of a tag. It is part of every cache key of that tag.</summary>
    Task<long> GetTagVersionAsync(string tag, CancellationToken ct = default);

    /// <summary>O(1) invalidation of every key under a tag (just bumps the version).</summary>
    Task InvalidateTagAsync(string tag, CancellationToken ct = default);
}
