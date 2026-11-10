using System.Reflection;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Validation;
using E_Commerce.Application.Behaviors;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Orders.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace E_Commerce.Application;

public static class DependencyInjection
{
    /// <summary>Registers the mediator, every handler / validator (auto-discovered) and the pipeline.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.Configure<MediaSettings>(configuration.GetSection(MediaSettings.SectionName));
        services.Configure<PaymentSettings>(configuration.GetSection(PaymentSettings.SectionName));
        services.Configure<PerformanceSettings>(configuration.GetSection(PerformanceSettings.SectionName));
        services.Configure<NotificationSettings>(configuration.GetSection(NotificationSettings.SectionName));

        services.AddScoped<ISender, Sender>();
        RegisterClosedImplementations(services, assembly, typeof(IRequestHandler<,>));
        RegisterClosedImplementations(services, assembly, typeof(IValidator<>));

        // Pipeline order = registration order (outermost first).
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(QueryCachingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(CacheInvalidationBehavior<,>));

        services.AddSingleton<IImageUrlBuilder, ImageUrlBuilder>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<OrderPricingService>();
        services.AddScoped<OrderStockService>();
        services.AddScoped<OrderPaymentRecorder>();
        services.AddScoped<Features.Auth.AuthTokenIssuer>();

        return services;
    }

    private static void RegisterClosedImplementations(IServiceCollection services, Assembly assembly, Type openInterface)
    {
        var implementations = assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false });

        foreach (var implementation in implementations)
        {
            var interfaces = implementation.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == openInterface);

            foreach (var serviceType in interfaces)
                services.AddScoped(serviceType, implementation);
        }
    }
}
