namespace E_Commerce.Application.Abstractions.Services;

public interface ICouponRedemption
{
    /// <summary>
    /// Counts one use of the coupon as a single atomic UPDATE. False when the usage limit was
    /// reached (or the coupon was disabled) in the meantime.
    /// </summary>
    Task<bool> TryUseAsync(string code, CancellationToken ct = default);
}
