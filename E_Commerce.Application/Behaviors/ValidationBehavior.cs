using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Validation;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Behaviors;

/// <summary>
/// Validates every request BEFORE its handler runs:
/// 1) DataAnnotations ([Required], [Range] ...) including nested objects and lists,
/// 2) every custom <see cref="IValidator{T}"/> registered for the request.
/// Invalid requests short-circuit with a 400-type Result (no exception thrown).
/// </summary>
internal sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var errors = DataAnnotationsValidator.Validate(request);

        foreach (var validator in validators)
            errors.AddRange(validator.Validate(request));

        if (errors.Count == 0)
            return await next();

        if (ResultFactory.IsResult(typeof(TResponse)))
            return ResultFactory.Failure<TResponse>(errors);

        throw new InvalidOperationException(
            $"Validation failed for {typeof(TRequest).Name}: {string.Join("; ", errors.Select(e => e.Description))}");
    }
}
