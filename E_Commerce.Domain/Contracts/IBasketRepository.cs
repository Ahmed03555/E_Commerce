using E_Commerce.Domain.Entities.Baskets;

namespace E_Commerce.Domain.Contracts;

/// <summary>Baskets live in Redis (fast, short-lived, auto-expiring).</summary>
public interface IBasketRepository
{
    Task<CustomerBasket?> GetAsync(string id, CancellationToken ct = default);
    Task<CustomerBasket?> UpsertAsync(CustomerBasket basket, TimeSpan? timeToLive = null, CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);

    /// <summary>
    /// Distributed lock so one basket can't be checked out twice at the same time (double click,
    /// client retry, two replicas). Returns null when somebody else holds it; dispose to release.
    /// </summary>
    Task<IAsyncDisposable?> TryLockCheckoutAsync(string basketId, CancellationToken ct = default);
}
