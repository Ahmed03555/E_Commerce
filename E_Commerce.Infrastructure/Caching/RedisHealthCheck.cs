using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace E_Commerce.Infrastructure.Caching;

/// <summary>Readiness probe for the load balancer: is Redis reachable?</summary>
internal sealed class RedisHealthCheck(IConnectionMultiplexer redis) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            var latency = await redis.GetDatabase().PingAsync();
            return HealthCheckResult.Healthy($"Redis ping {latency.TotalMilliseconds:0.0} ms");
        }
        catch (Exception ex)
        {
            // Degraded (not Unhealthy): the API still works without Redis, just slower.
            return HealthCheckResult.Degraded("Redis is unreachable", ex);
        }
    }
}
