using E_Commerce.Application.Common;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace E_Commerce.Api.Extensions;

/// <summary>
/// OpenTelemetry: traces (HTTP → handler → SQL / Redis / Stripe), metrics and logs.
/// Set "OpenTelemetry:OtlpEndpoint" (e.g. http://otel:18889) to see every request as a
/// waterfall and spot SLOW endpoints / queries immediately.
/// </summary>
public static class ObservabilityExtensions
{
    public static WebApplicationBuilder AddObservability(this WebApplicationBuilder builder)
    {
        var otlpEndpoint = builder.Configuration["OpenTelemetry:OtlpEndpoint"];
        var useConsole = builder.Configuration.GetValue<bool>("OpenTelemetry:ConsoleExporter");
        var serviceName = builder.Configuration["OpenTelemetry:ServiceName"] ?? "E_Commerce.Api";

        // 1.0 = trace everything; lower it in production (e.g. 0.1) to cut tracing overhead.
        var sampleRatio = builder.Configuration.GetValue("OpenTelemetry:TraceSampleRatio", 1.0);

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(
                serviceName,
                serviceVersion: typeof(ObservabilityExtensions).Assembly.GetName().Version?.ToString(),
                serviceInstanceId: Environment.MachineName)) // distinguishes instances behind the load balancer
            .WithTracing(tracing =>
            {
                tracing
                    .SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(sampleRatio)))
                    .AddSource(ApplicationDiagnostics.SourceName) // one span per command / query
                    .AddAspNetCoreInstrumentation(o =>
                    {
                        o.RecordException = true;
                        o.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/health")
                                          && !ctx.Request.Path.StartsWithSegments("/hangfire")
                                          && !ctx.Request.Path.StartsWithSegments("/Files");
                    })
                    .AddHttpClientInstrumentation() // Stripe calls (+ their duration / timeouts)
                    .AddEntityFrameworkCoreInstrumentation(); // every SQL command

                if (!string.IsNullOrWhiteSpace(otlpEndpoint)) tracing.AddOtlpExporter(o => o.Endpoint = new Uri(otlpEndpoint));
                if (useConsole) tracing.AddConsoleExporter();
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(ApplicationDiagnostics.SourceName) // orders, revenue, cache hits/misses, handler duration
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    // Saturation signals: queued connections/requests and rate-limit rejections.
                    .AddMeter("Microsoft.AspNetCore.Server.Kestrel", "Microsoft.AspNetCore.RateLimiting")
                    .AddRuntimeInstrumentation(); // GC, thread pool, exceptions

                if (!string.IsNullOrWhiteSpace(otlpEndpoint)) metrics.AddOtlpExporter(o => o.Endpoint = new Uri(otlpEndpoint));
            });

        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeScopes = true;
            logging.IncludeFormattedMessage = true;
            if (!string.IsNullOrWhiteSpace(otlpEndpoint)) logging.AddOtlpExporter(o => o.Endpoint = new Uri(otlpEndpoint));
        });

        return builder;
    }
}
