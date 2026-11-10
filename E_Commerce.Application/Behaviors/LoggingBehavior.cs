using System.Diagnostics;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace E_Commerce.Application.Behaviors;

/// <summary>
/// Outermost behaviour: opens an OpenTelemetry span per command / query, records
/// duration metrics and logs SLOW handlers (threshold from "Performance" settings).
/// </summary>
internal sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger,
    IOptions<PerformanceSettings> options)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly string RequestName = typeof(TRequest).Name;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        using var activity = ApplicationDiagnostics.ActivitySource.StartActivity(RequestName);
        activity?.SetTag("app.request", RequestName);

        var startedAt = Stopwatch.GetTimestamp();
        var success = false;
        try
        {
            var response = await next();

            if (response is Result { IsFailure: true } failed)
            {
                activity?.SetStatus(ActivityStatusCode.Error, failed.FirstError.Code);
                activity?.SetTag("app.error.code", failed.FirstError.Code);
                logger.LogInformation("{Request} completed with error {ErrorCode}: {ErrorDescription}",
                    RequestName, failed.FirstError.Code, failed.FirstError.Description);
            }
            else
            {
                success = true;
            }

            return response;
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            logger.LogError(ex, "{Request} threw an unhandled exception", RequestName);
            throw;
        }
        finally
        {
            var elapsedMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            ApplicationDiagnostics.RequestDuration.Record(elapsedMs,
                new KeyValuePair<string, object?>("request", RequestName),
                new KeyValuePair<string, object?>("success", success));

            if (elapsedMs > options.Value.SlowRequestThresholdMs)
            {
                activity?.SetTag("app.slow", true);
                logger.LogWarning("SLOW request {Request} took {ElapsedMs:0} ms (threshold {Threshold} ms)",
                    RequestName, elapsedMs, options.Value.SlowRequestThresholdMs);
            }
        }
    }
}
