namespace E_Commerce.Application.Features.Reports;

public sealed record DashboardDto(
    DateTimeOffset From,
    DateTimeOffset To,
    decimal Revenue,
    int OrdersCount,
    decimal AverageOrderValue,
    IReadOnlyDictionary<string, int> OrdersByStatus,
    IReadOnlyList<TopProductDto> TopProducts,
    IReadOnlyList<DailySalesDto> SalesByDay,
    int LowStockProducts,
    int ActiveProducts,
    decimal InventoryValue);

public sealed record TopProductDto(int ProductId, string ProductName, int QuantitySold, decimal Revenue);

public sealed record DailySalesDto(DateOnly Date, int Orders, decimal Revenue);
