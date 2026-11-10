using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace E_Commerce.Application.Common;

/// <summary>
/// OpenTelemetry sources for the Application layer. The API registers these names
/// so every command / query appears as a span and business metrics are exported.
/// </summary>
public static class ApplicationDiagnostics
{
    public const string SourceName = "E_Commerce.Application";

    public static readonly ActivitySource ActivitySource = new(SourceName);
    public static readonly Meter Meter = new(SourceName);

    public static readonly Histogram<double> RequestDuration =
        Meter.CreateHistogram<double>("app.request.duration", "ms", "Duration of commands / queries");

    public static readonly Counter<long> OrdersCreated =
        Meter.CreateCounter<long>("app.orders.created", description: "Number of orders created");

    public static readonly Counter<double> Revenue =
        Meter.CreateCounter<double>("app.orders.revenue", description: "Total value of created orders");

    public static readonly Counter<long> CacheHits = Meter.CreateCounter<long>("app.cache.hits");
    public static readonly Counter<long> CacheMisses = Meter.CreateCounter<long>("app.cache.misses");
}
