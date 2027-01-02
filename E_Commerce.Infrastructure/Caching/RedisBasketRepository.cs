using System.Text.Json;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Baskets;
using StackExchange.Redis;

namespace E_Commerce.Infrastructure.Caching;

/// <summary>Baskets as JSON strings in Redis with a sliding 7-day expiry.</summary>
internal sealed class RedisBasketRepository(IConnectionMultiplexer redis) : IBasketRepository
{
    private const string KeyPrefix = "basket:";
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromDays(7);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private IDatabase Db => redis.GetDatabase();

    public async Task<CustomerBasket?> GetAsync(string id, CancellationToken ct = default)
    {
        var value = await Db.StringGetAsync(KeyPrefix + id);
        return value.IsNullOrEmpty ? null : JsonSerializer.Deserialize<CustomerBasket>((string)value!, Json);
    }

    public async Task<CustomerBasket?> UpsertAsync(CustomerBasket basket, TimeSpan? timeToLive = null, CancellationToken ct = default)
    {
        var saved = await Db.StringSetAsync(KeyPrefix + basket.Id, JsonSerializer.Serialize(basket, Json), timeToLive ?? DefaultTtl);
        return saved ? basket : null;
    }

    public Task<bool> DeleteAsync(string id, CancellationToken ct = default) => Db.KeyDeleteAsync(KeyPrefix + id);

    public async Task<IAsyncDisposable?> TryLockCheckoutAsync(string basketId, CancellationToken ct = default)
    {
        RedisKey key = "checkout-lock:" + basketId;
        RedisValue token = Guid.NewGuid().ToString("N");

        // The expiry frees the lock if this instance dies in the middle of a checkout.
        return await Db.LockTakeAsync(key, token, TimeSpan.FromSeconds(60))
            ? new CheckoutLock(Db, key, token)
            : null;
    }

    private sealed class CheckoutLock(IDatabase db, RedisKey key, RedisValue token) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try { await db.LockReleaseAsync(key, token); }
            catch (Exception ex) when (ex is RedisException or TimeoutException) { /* expires by itself */ }
        }
    }
}
