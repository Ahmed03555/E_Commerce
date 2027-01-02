using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Baskets;

namespace E_Commerce.Application.Features.Basket;

/// <summary>
/// Read → change → write of one basket under its lock, so parallel requests (two tabs, double
/// click, a checkout in progress) can't silently overwrite each other.
/// </summary>
internal static class BasketEditor
{
    public const int MaxLines = 100;
    public const int MaxQuantity = 100;

    public static async Task<Result<BasketDto>> EditAsync(
        IBasketRepository baskets,
        string basketId,
        bool createIfMissing,
        Func<CustomerBasket, Task<Result>> change,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(basketId) || basketId.Length > 100)
            return BasketErrors.NotFound(basketId);

        await using var editLock = await baskets.TryLockCheckoutAsync(basketId, ct);
        if (editLock is null) return BasketErrors.Busy;

        var basket = await baskets.GetAsync(basketId, ct);
        if (basket is null && !createIfMissing) return BasketErrors.NotFound(basketId);
        basket ??= new CustomerBasket { Id = basketId };

        var changed = await change(basket);
        if (changed.IsFailure) return Result<BasketDto>.Fail(changed.Errors);

        var saved = await baskets.UpsertAsync(basket, ct: ct);
        return saved is null ? BasketErrors.SaveFailed : saved.ToDto();
    }
}
