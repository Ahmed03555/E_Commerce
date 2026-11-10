namespace E_Commerce.Application.Abstractions.Caching;

/// <summary>
/// Implement on a query to cache its successful result automatically
/// (see QueryCachingBehavior). Implement it EXPLICITLY so the members are not
/// bound from the query string / shown in Swagger.
/// </summary>
public interface ICacheableQuery
{
    /// <summary>Unique key for this query + its parameters.</summary>
    string CacheKey { get; }

    /// <summary>Group of keys that are invalidated together (see <see cref="CacheTags"/>).</summary>
    string CacheTag { get; }

    /// <summary>Null = default duration from configuration.</summary>
    TimeSpan? CacheDuration { get; }
}

/// <summary>Implement on a command to invalidate cache tags after it succeeds.</summary>
public interface ICacheInvalidator
{
    IReadOnlyList<string> CacheTagsToInvalidate { get; }
}

public static class CacheTags
{
    public const string Products = "products";
    public const string Catalog = "catalog";   // brands, types, delivery methods
    public const string Reports = "reports";
    public const string Coupons = "coupons";
}
