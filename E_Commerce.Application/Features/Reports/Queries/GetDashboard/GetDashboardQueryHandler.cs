using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Reports.Queries.GetDashboard;

internal sealed class GetDashboardQueryHandler(IReportingService reporting, TimeProvider clock)
    : IQueryHandler<GetDashboardQuery, DashboardDto>
{
    public async Task<Result<DashboardDto>> Handle(GetDashboardQuery query, CancellationToken ct)
    {
        var to = query.To ?? clock.GetUtcNow();
        var from = query.From ?? to.AddDays(-30);
        if (from > to) return Error.Validation("Dashboard.InvalidRange", "'From' must be before 'To'.");

        return await reporting.GetDashboardAsync(from, to, ct);
    }
}
