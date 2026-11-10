namespace E_Commerce.Application.Common;

public static class Money
{
    /// <summary>12.34 → 1234 (payment providers expect the smallest currency unit).</summary>
    public static long ToMinorUnits(decimal amount) =>
        (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

    public static decimal FromMinorUnits(long amount) => amount / 100m;
}
