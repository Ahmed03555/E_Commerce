using System.IO.Compression;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using E_Commerce.Api.Common;
using E_Commerce.Api.Controllers;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.OpenApi.Models;

namespace E_Commerce.Api.Extensions;

public static class ApiServiceExtensions
{
    public const string FrontendCorsPolicy = "Frontend";
    public const string AuthRateLimitPolicy = "auth";
    public const string FastTimeoutPolicy = "fast";

    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton<ICurrentUser, CurrentUser>();

        services.AddRouting(o => o.LowercaseUrls = true);
        services
            .AddControllers()
            .AddJsonOptions(o =>
            {
                o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull; // smaller payloads
            })
            .ConfigureApiBehaviorOptions(o =>
            {
                // Model-binding / DataAnnotations errors use the SAME error shape as handler errors.
                o.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState
                        .Where(e => e.Value?.Errors.Count > 0)
                        .SelectMany(e => e.Value!.Errors.Select(err => Error.Validation(
                            string.IsNullOrEmpty(e.Key) ? "Request" : e.Key,
                            string.IsNullOrEmpty(err.ErrorMessage) ? "Invalid value." : err.ErrorMessage)))
                        .ToList();
                    return ApiController.ToProblem(errors);
                };
            });

        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddResponseCompressionWithBrotli();
        services.AddRateLimiting();
        services.AddRequestTimeouts(o =>
        {
            o.DefaultPolicy = new RequestTimeoutPolicy { Timeout = TimeSpan.FromSeconds(30) };
            o.AddPolicy(FastTimeoutPolicy, TimeSpan.FromSeconds(5));
        });

        services.AddCors(o => o.AddPolicy(FrontendCorsPolicy, policy => policy
            .WithOrigins(configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:4200", "http://localhost:3000"])
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("Server-Timing", "Retry-After")));

        // Behind nginx / a cloud load balancer: trust X-Forwarded-For / -Proto.
        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.KnownIPNetworks.Clear();
            o.KnownProxies.Clear();
        });

        services.AddSwagger();
        return services;
    }

    private static void AddResponseCompressionWithBrotli(this IServiceCollection services)
    {
        services.AddResponseCompression(o =>
        {
            o.EnableForHttps = true;
            o.Providers.Add<BrotliCompressionProvider>(); // ~15-20 % smaller than gzip for JSON
            o.Providers.Add<GzipCompressionProvider>();
            o.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["application/problem+json", "image/svg+xml"]);
        });
        services.Configure<BrotliCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
        services.Configure<GzipCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
    }

    private static void AddRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = (context, _) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "10";
                return ValueTask.CompletedTask;
            };

            // Global: 200 requests / 10 s per client IP.
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
                RateLimitPartition.GetFixedWindowLimiter(
                    http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 200, Window = TimeSpan.FromSeconds(10), QueueLimit = 0 }));

            // Login / register: 10 / minute per IP (brute-force protection).
            o.AddPolicy(AuthRateLimitPolicy, http =>
                RateLimitPartition.GetFixedWindowLimiter(
                    http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });
    }

    private static void AddSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(o =>
        {
            o.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "E-Commerce API",
                Version = "v1",
                Description = "Clean Architecture + CQRS e-commerce / ERP backend by Ahmed Yasser.",
            });
            o.CustomSchemaIds(t => t.FullName!.Replace("+", "."));

            var scheme = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Paste the JWT from /api/auth/login",
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" },
            };
            o.AddSecurityDefinition("Bearer", scheme);
            o.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = [] });
        });
    }
}
