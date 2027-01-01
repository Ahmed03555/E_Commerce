using System.Diagnostics;
using System.Text.Json;
using E_Commerce.Api.Common;
using Hangfire;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.Net.Http.Headers;

namespace E_Commerce.Api.Extensions;

public static class ApiPipelineExtensions
{
    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseForwardedHeaders();           // real client IP / scheme behind the load balancer
        app.UseExceptionHandler();
        app.UseResponseCompression();        // Brotli / gzip for JSON

        app.Use(async (context, next) =>     // Server-Timing header → visible in browser DevTools
        {
            var started = Stopwatch.GetTimestamp();
            context.Response.OnStarting(() =>
            {
                var ms = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                context.Response.Headers.Append("Server-Timing", $"app;dur={ms:0.0}");
                context.Response.Headers.Append("X-Instance", Environment.MachineName); // which replica answered
                return Task.CompletedTask;
            });
            await next();
        });

        if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
        {
            app.UseSwagger();
            app.UseSwaggerUI(o => o.DisplayRequestDuration());
        }

        app.UseStaticImages();

        app.UseRouting();
        app.UseCors(ApiServiceExtensions.FrontendCorsPolicy);
        app.UseRateLimiter();
        app.UseRequestTimeouts();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();
        app.MapHealthEndpoints();
        app.MapHangfireDashboard("/hangfire", new DashboardOptions
        {
            Authorization = [new HangfireDashboardAuthorizationFilter(app.Environment)],
            DashboardTitle = "E-Commerce background jobs",
        });

        return app;
    }

    /// <summary>
    /// /Files/** with long browser/CDN caching + automatic AVIF/WebP negotiation.
    /// Put a CDN in front (Media:CdnBaseUrl) and the API never serves the same image twice.
    /// </summary>
    private static void UseStaticImages(this WebApplication app)
    {
        var root = Path.Combine(app.Environment.ContentRootPath, "Files");
        Directory.CreateDirectory(root);

        var contentTypes = new FileExtensionContentTypeProvider();
        contentTypes.Mappings[".avif"] = "image/avif";
        contentTypes.Mappings[".webp"] = "image/webp";

        app.UseMiddleware<ImageFormatNegotiationMiddleware>();
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(root),
            RequestPath = "/Files",
            ContentTypeProvider = contentTypes,
            OnPrepareResponse = ctx =>
            {
                // Uploaded files get unique names → safe to cache for 30 days.
                ctx.Context.Response.Headers[HeaderNames.CacheControl] = "public,max-age=2592000";
                ctx.Context.Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
                ctx.Context.Response.Headers.Append(HeaderNames.Vary, HeaderNames.Accept);
            },
        });
    }

    private static void MapHealthEndpoints(this WebApplication app)
    {
        // Liveness: the process is up (no dependencies checked).
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });

        // Readiness: DBs + Redis; the load balancer only routes traffic to ready instances.
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready"),
            ResponseWriter = async (context, report) =>
            {
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(new
                {
                    status = report.Status.ToString(),
                    instance = Environment.MachineName,
                    durationMs = report.TotalDuration.TotalMilliseconds,
                    checks = report.Entries.Select(e => new { name = e.Key, status = e.Value.Status.ToString(), e.Value.Description }),
                }));
            },
        });
    }
}
