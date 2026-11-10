using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Behaviors;

/// <summary>After a successful <see cref="ICacheInvalidator"/> command, invalidates its cache tags.</summary>
internal sealed class CacheInvalidationBehavior<TRequest, TResponse>(ICacheService cache)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var response = await next();

        if (request is ICacheInvalidator invalidator && response is Result { IsSuccess: true })
        {
            foreach (var tag in invalidator.CacheTagsToInvalidate)
                await cache.InvalidateTagAsync(tag, ct);
        }

        return response;
    }
}
