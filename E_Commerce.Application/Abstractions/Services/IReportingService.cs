using E_Commerce.Application.Features.Reports;

namespace E_Commerce.Application.Abstractions.Services;

/// <summary>
/// Aggregation queries (GROUP BY / SUM) for the admin dashboard.
/// Implemented in Infrastructure where the independent queries run in parallel.
/// </summary>
public interface IReportingService
{
    Task<DashboardDto> GetDashboardAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default);
}
