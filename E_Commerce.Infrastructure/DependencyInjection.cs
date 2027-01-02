using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Infrastructure.BackgroundJobs;
using E_Commerce.Infrastructure.Caching;
using E_Commerce.Infrastructure.Email;
using E_Commerce.Infrastructure.Files;
using E_Commerce.Infrastructure.Identity;
using E_Commerce.Infrastructure.Payments;
using E_Commerce.Infrastructure.Persistence;
using E_Commerce.Infrastructure.Persistence.Interceptors;
using E_Commerce.Infrastructure.Persistence.Repositories;
using E_Commerce.Infrastructure.Persistence.Seeding;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace E_Commerce.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var storeConnection = configuration.GetConnectionString("DefaultConnection")
                              ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is missing.");
        var identityConnection = configuration.GetConnectionString("IdentityConnection")
                                 ?? throw new InvalidOperationException("ConnectionStrings:IdentityConnection is missing.");
        var redisConnection = configuration.GetConnectionString("RedisConnection") ?? "localhost:6379";

        services.AddPersistence(storeConnection, identityConnection);
        services.AddRedis(redisConnection);
        services.AddIdentityAndJwt(configuration);
        services.AddExternalServices(configuration);
        services.AddBackgroundJobs(configuration, storeConnection);

        services.AddHealthChecks()
            .AddDbContextCheck<StoreDbContext>("store-db", tags: ["ready"])
            .AddDbContextCheck<StoreIdentityDbContext>("identity-db", tags: ["ready"])
            .AddCheck<RedisHealthCheck>("redis", tags: ["ready"]);

        return services;
    }

    /// <summary>Run once at startup (after Build, before Run): migrations + seed + recurring jobs.</summary>
    public static async Task InitializeInfrastructureAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        // Connect() is synchronous: do it once here, not on the first requests (thread pool starvation).
        services.GetRequiredService<IConnectionMultiplexer>();

        await using (var scope = services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(ct);
        }

        var recurring = services.GetRequiredService<IRecurringJobManager>();
        var backup = services.GetRequiredService<IOptions<BackupSettings>>().Value;

        if (backup.Enabled)
            recurring.AddOrUpdate<DatabaseBackupJob>("database-backup", job => job.RunAsync(), backup.Cron);
        else
            recurring.RemoveIfExists("database-backup");

        recurring.AddOrUpdate<IRefreshTokenCleanupJob>("refresh-token-cleanup", job => job.RunAsync(), "30 3 * * *");

        recurring.AddOrUpdate<ILowStockAlertJob>("low-stock-alert", job => job.RunAsync(), "0 7 * * *");

        // Make sure every existing image has a WebP twin (no-op when they already exist).
        services.GetRequiredService<IBackgroundJobClient>().Enqueue<IImageOptimizationJob>(job => job.OptimizeAllAsync());
    }

    private static void AddPersistence(this IServiceCollection services, string storeConnection, string identityConnection)
    {
        services.AddSingleton<AuditInterceptor>();
        services.AddSingleton<SlowQueryInterceptor>();

        // CONNECTION POOLING: DbContext pooling (contexts are reused) on top of ADO.NET
        // connection pooling (Min/Max Pool Size in the connection string).
        services.AddPooledDbContextFactory<StoreDbContext>((sp, options) =>
        {
            ConfigureSqlServer(options, storeConnection);
            options.AddInterceptors(sp.GetRequiredService<AuditInterceptor>(), sp.GetRequiredService<SlowQueryInterceptor>());
        }, poolSize: 512);

        // Request-scoped context for the write side (Unit of Work), rented from the same pool.
        services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<StoreDbContext>>().CreateDbContext());

        services.AddDbContextPool<StoreIdentityDbContext>(options => ConfigureSqlServer(options, identityConnection), poolSize: 256);

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton(typeof(IReadRepository<>), typeof(ReadRepository<>));
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<ICouponRedemption, CouponRedemption>();
        services.AddSingleton<IReportingService, ReportingService>();

        services.AddScoped<CatalogDataSeeder>();
        services.AddScoped<IdentityDataSeeder>();
        services.AddScoped<DatabaseInitializer>();
    }

    private static void ConfigureSqlServer(DbContextOptionsBuilder options, string connectionString) =>
        options.UseSqlServer(connectionString, sql =>
        {
            sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
            sql.CommandTimeout(30);
            sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SingleQuery);
        });

    private static void AddRedis(this IServiceCollection services, string connection)
    {
        // ONE multiplexer for the whole app (it is thread-safe and pools the connection itself).
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var options = ConfigurationOptions.Parse(connection);
            options.AbortOnConnectFail = false; // start even if Redis is down; reconnect in the background
            options.ConnectTimeout = 5000;
            options.SyncTimeout = 2000;
            options.AsyncTimeout = 2000;
            return ConnectionMultiplexer.Connect(options);
        });

        services.AddMemoryCache(o => o.SizeLimit = 10_000); // bounded: keys come from user input
        services.AddSingleton<ICacheService, TwoLevelCacheService>();
        services.AddSingleton<IBasketRepository, RedisBasketRepository>();
    }

    private static void AddExternalServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Stripe: pooled HttpClient with a hard TIMEOUT.
        services.AddHttpClient(StripePaymentGateway.HttpClientName, (sp, client) =>
        {
            var seconds = sp.GetRequiredService<IOptions<PaymentSettings>>().Value.TimeoutSeconds;
            client.Timeout = TimeSpan.FromSeconds(seconds <= 0 ? 10 : seconds);
        });
        services.AddScoped<IPaymentGateway, StripePaymentGateway>();

        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
    }

    private static void AddBackgroundJobs(this IServiceCollection services, IConfiguration configuration, string storeConnection)
    {
        services.Configure<BackupSettings>(configuration.GetSection(BackupSettings.SectionName));

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseFilter(new QueueByJobFilter())
            .UseSqlServerStorage(storeConnection, new SqlServerStorageOptions
            {
                PrepareSchemaIfNecessary = true,
                SchemaName = "jobs",
                SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                QueuePollInterval = TimeSpan.Zero,
                UseRecommendedIsolationLevel = true,
                DisableGlobalLocks = true,
            }));

        // "Jobs:Enabled=false" → API-only instance (it still enqueues); a worker instance processes.
        if (configuration.GetValue("Jobs:Enabled", true))
        {
            var queues = configuration.GetSection("Jobs:Queues").Get<string[]>();
            var workers = configuration.GetValue<int?>("Jobs:WorkerCount");

            services.AddHangfireServer(options =>
            {
                options.Queues = queues is { Length: > 0 } ? queues : JobQueues.All;
                options.WorkerCount = workers ?? Math.Max(2, Environment.ProcessorCount * 2);
                options.ServerName = $"{Environment.MachineName}:{Environment.ProcessId}";
            });
        }

        services.AddSingleton<IBackgroundJobService, HangfireJobService>();
        services.AddScoped<IOrderNotificationJob, OrderNotificationJob>();
        services.AddScoped<IImageOptimizationJob, ImageOptimizationJob>();
        services.AddScoped<IPaymentEventJob, PaymentEventJob>();
        services.AddScoped<IDatabaseBackupJob, DatabaseBackupJob>();
        services.AddScoped<DatabaseBackupJob>();
        services.AddScoped<ILowStockAlertJob, LowStockAlertJob>();
        services.AddScoped<IAccountEmailJob, AccountEmailJob>();
        services.AddScoped<IRefreshTokenCleanupJob, RefreshTokenCleanupJob>();
    }
}
