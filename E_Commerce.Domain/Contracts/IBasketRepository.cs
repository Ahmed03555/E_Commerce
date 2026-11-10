using E_Commerce.Domain.Entities.Baskets;

namespace E_Commerce.Domain.Contracts;

/// <summary>Baskets live in Redis (fast, short-lived, auto-expiring).</summary>
public interface IBasketRepository
{
    Task<CustomerBasket?> GetAsync(string id, CancellationToken ct = default);
    Task<CustomerBasket?> UpsertAsync(CustomerBasket basket, TimeSpan? timeToLive = null, CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);
}
