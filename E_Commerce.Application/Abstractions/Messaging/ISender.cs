namespace E_Commerce.Application.Abstractions.Messaging;

/// <summary>Dispatches a command / query to its single handler through the pipeline.</summary>
public interface ISender
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default);
}
