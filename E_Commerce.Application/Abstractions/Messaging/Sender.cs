using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace E_Commerce.Application.Abstractions.Messaging;

/// <summary>
/// Lightweight in-process mediator (MediatR-like, zero dependencies, no license).
/// Reflection happens ONCE per request type; after that dispatch is a dictionary lookup.
/// </summary>
internal sealed class Sender(IServiceProvider serviceProvider) : ISender
{
    private static readonly ConcurrentDictionary<Type, object> Wrappers = new();

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wrapper = (RequestHandlerWrapper<TResponse>)Wrappers.GetOrAdd(
            request.GetType(),
            static requestType => Activator.CreateInstance(
                typeof(RequestHandlerWrapperImpl<,>).MakeGenericType(requestType, typeof(TResponse)))!);

        return wrapper.Handle(request, serviceProvider, ct);
    }
}

internal abstract class RequestHandlerWrapper<TResponse>
{
    public abstract Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider serviceProvider, CancellationToken ct);
}

internal sealed class RequestHandlerWrapperImpl<TRequest, TResponse> : RequestHandlerWrapper<TResponse>
    where TRequest : IRequest<TResponse>
{
    public override Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider serviceProvider, CancellationToken ct)
    {
        var typedRequest = (TRequest)request;

        // The handler is resolved lazily: if validation short-circuits, it is never constructed.
        RequestHandlerDelegate<TResponse> pipeline = () =>
            serviceProvider.GetRequiredService<IRequestHandler<TRequest, TResponse>>().Handle(typedRequest, ct);

        // Build the chain from the inside out so the first registered behaviour is the outermost.
        var behaviors = serviceProvider.GetServices<IPipelineBehavior<TRequest, TResponse>>().ToArray();
        for (var i = behaviors.Length - 1; i >= 0; i--)
        {
            var behavior = behaviors[i];
            var next = pipeline;
            pipeline = () => behavior.Handle(typedRequest, next, ct);
        }

        return pipeline();
    }
}
