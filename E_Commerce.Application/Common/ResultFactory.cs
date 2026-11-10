using System.Collections.Concurrent;
using System.Reflection;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Common;

/// <summary>
/// Creates <see cref="Result"/> / <see cref="Result{TValue}"/> instances when only the
/// generic TResponse is known (used by pipeline behaviours). Reflection is cached per type.
/// </summary>
internal static class ResultFactory
{
    private static readonly ConcurrentDictionary<Type, Func<IReadOnlyList<Error>, object>> FailureFactories = new();

    public static bool IsResult(Type type) =>
        type == typeof(Result) || IsGenericResult(type);

    public static bool IsGenericResult(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Result<>);

    public static TResponse Failure<TResponse>(IReadOnlyList<Error> errors)
    {
        if (typeof(TResponse) == typeof(Result))
            return (TResponse)(object)Result.Fail(errors);

        var factory = FailureFactories.GetOrAdd(typeof(TResponse), static type =>
        {
            var method = type.GetMethod(
                nameof(Result.Fail),
                BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly,
                [typeof(IReadOnlyList<Error>)])
                ?? throw new InvalidOperationException($"{type} has no Fail(IReadOnlyList<Error>) method.");

            return errors => method.Invoke(null, [errors])!;
        });

        return (TResponse)factory(errors);
    }
}
