namespace E_Commerce.Application.Common;

/// <summary>
/// Base for paginated queries. PageIndex is 1-based; PageSize is clamped to
/// [1, MaxPageSize] so a client can never request 100k rows at once.
/// </summary>
public abstract record PagedQuery
{
    public const int MaxPageSize = 50;
    public const int MaxPageIndex = 100_000;
    public const int DefaultPageSize = 12;

    private readonly int _pageIndex = 1;
    private readonly int _pageSize = DefaultPageSize;

    public int PageIndex
    {
        get => _pageIndex;
        init => _pageIndex = value < 1 ? 1 : Math.Min(value, MaxPageIndex); // avoids int overflow in Skip
    }

    public int PageSize
    {
        get => _pageSize;
        init => _pageSize = value < 1 ? DefaultPageSize : Math.Min(value, MaxPageSize);
    }
}
