using System.Data.Common;
using System.Diagnostics;
using E_Commerce.Application.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace E_Commerce.Infrastructure.Persistence.Interceptors;

/// <summary>Logs every SQL command slower than the threshold (and tags the current trace span).</summary>
internal sealed class SlowQueryInterceptor(ILogger<SlowQueryInterceptor> logger, IOptions<PerformanceSettings> options)
    : DbCommandInterceptor
{
    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, DbDataReader result, CancellationToken ct = default)
    {
        Check(command, eventData.Duration);
        return base.ReaderExecutedAsync(command, eventData, result, ct);
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken ct = default)
    {
        Check(command, eventData.Duration);
        return base.NonQueryExecutedAsync(command, eventData, result, ct);
    }

    public override ValueTask<object?> ScalarExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, object? result, CancellationToken ct = default)
    {
        Check(command, eventData.Duration);
        return base.ScalarExecutedAsync(command, eventData, result, ct);
    }

    private void Check(DbCommand command, TimeSpan duration)
    {
        // SQL is usually far faster than a whole request → use a fraction of the request threshold.
        var thresholdMs = Math.Max(100, options.Value.SlowRequestThresholdMs / 2);
        if (duration.TotalMilliseconds < thresholdMs) return;

        Activity.Current?.SetTag("db.slow", true);
        logger.LogWarning("SLOW SQL ({ElapsedMs:0} ms): {Sql}", duration.TotalMilliseconds, command.CommandText);
    }
}
