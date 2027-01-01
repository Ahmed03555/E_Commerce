using System.Text.Json;
using E_Commerce.Application.Abstractions.Caching;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace E_Commerce.Infrastructure.Caching;

/// <summary>
/// L1 = in-process memory (nanoseconds, per instance, max 30 s)
/// L2 = Redis (shared by every app instance behind the load balancer).
/// Any Redis failure is logged and swallowed: the request just goes to the database.
/// </summary>
internal sealed class TwoLevelCacheService(
    IConnectionMultiplexer redis,
    IMemoryCache memory,
    ILogger<TwoLevelCacheService> logger) : ICacheService
{
    private const string KeyPrefix = "cache:";
    private const string TagPrefix = "cache-tag:";
    private static readonly TimeSpan MaxLocalTtl = TimeSpan.FromSeconds(30);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        if (memory.TryGetValue(key, out T? local)) return local;

        try
        {
            var value = await redis.GetDatabase().StringGetAsync(KeyPrefix + key);
            if (value.IsNullOrEmpty) return default;

            var result = JsonSerializer.Deserialize<T>((string)value!, Json);
            SetLocal(key, result, TimeSpan.FromSeconds(15));
            return result;
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            logger.LogWarning(ex, "Redis GET failed for {Key}; falling back to the database", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan timeToLive, CancellationToken ct = default)
    {
        SetLocal(key, value, timeToLive < MaxLocalTtl ? timeToLive : MaxLocalTtl);

        try
        {
            var payload = JsonSerializer.Serialize(value, Json);
            await redis.GetDatabase().StringSetAsync(KeyPrefix + key, payload, timeToLive);
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            logger.LogWarning(ex, "Redis SET failed for {Key}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        memory.Remove(key);
        try
        {
            await redis.GetDatabase().KeyDeleteAsync(KeyPrefix + key);
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            logger.LogWarning(ex, "Redis DEL failed for {Key}", key);
        }
    }

    public async Task<long> GetTagVersionAsync(string tag, CancellationToken ct = default)
    {
        try
        {
            var value = await redis.GetDatabase().StringGetAsync(TagPrefix + tag);
            return value.IsNullOrEmpty ? 0 : (long)value;
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            logger.LogWarning(ex, "Redis tag lookup failed for {Tag}", tag);
            return -1; // unique "offline" version → never reuses stale entries
        }
    }

    public async Task InvalidateTagAsync(string tag, CancellationToken ct = default)
    {
        try
        {
            // INCR is atomic → every instance immediately builds new keys for this tag.
            await redis.GetDatabase().StringIncrementAsync(TagPrefix + tag);
        }
        catch (Exception ex) when (IsCacheFailure(ex))
        {
            logger.LogWarning(ex, "Redis tag invalidation failed for {Tag}", tag);
        }
    }

    private void SetLocal<T>(string key, T value, TimeSpan timeToLive) =>
        memory.Set(key, value, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = timeToLive, Size = 1 });

    private static bool IsCacheFailure(Exception ex) =>
        ex is RedisException or TimeoutException or JsonException or ObjectDisposedException;
}
