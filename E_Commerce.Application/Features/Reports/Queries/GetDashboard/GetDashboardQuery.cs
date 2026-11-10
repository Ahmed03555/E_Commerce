using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Reports.Queries.GetDashboard;

/// <summary>Admin dashboard (sales KPIs, top products, stock). Cached 2 minutes.</summary>
public sealed record GetDashboardQuery : IQuery<DashboardDto>, ICacheableQuery
{
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }

    string ICacheableQuery.CacheKey => $"{From:yyyyMMdd}:{To:yyyyMMdd}";
    string ICacheableQuery.CacheTag => CacheTags.Reports;
    TimeSpan? ICacheableQuery.CacheDuration => TimeSpan.FromMinutes(2);
}
