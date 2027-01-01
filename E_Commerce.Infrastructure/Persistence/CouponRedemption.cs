using E_Commerce.Application.Abstractions.Services;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Persistence;

/// <summary>
/// UPDATE ... SET UsedCount = UsedCount + 1 WHERE Code = @code AND UsedCount &lt; MaxUses.
/// Parallel checkouts can't push a coupon past its limit (a read-then-write could).
/// </summary>
internal sealed class CouponRedemption(StoreDbContext db) : ICouponRedemption
{
    public async Task<bool> TryUseAsync(string code, CancellationToken ct = default)
    {
        var affected = await db.Coupons
            .Where(c => c.Code == code && c.IsActive && (c.MaxUses == null || c.UsedCount < c.MaxUses))
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.UsedCount, c => c.UsedCount + 1), ct);

        return affected == 1;
    }
}
