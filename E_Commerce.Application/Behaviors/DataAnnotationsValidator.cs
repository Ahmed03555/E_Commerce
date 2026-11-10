using System.Collections;
using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Behaviors;

/// <summary>
/// Recursive DataAnnotations validator (the built-in one only checks top-level properties).
/// Only walks into types that belong to this solution, so it never touches Streams, etc.
/// </summary>
internal static class DataAnnotationsValidator
{
    private const string SolutionNamespace = "E_Commerce";
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> NestedProperties = new();

    public static List<Error> Validate(object instance)
    {
        var errors = new List<Error>();
        ValidateObject(instance, prefix: null, errors, depth: 0);
        return errors;
    }

    private static void ValidateObject(object instance, string? prefix, List<Error> errors, int depth)
    {
        if (depth > 5) return; // defensive: no cycles in request models anyway

        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);

        foreach (var result in results)
        {
            var member = result.MemberNames.FirstOrDefault() ?? "Request";
            var code = prefix is null ? member : $"{prefix}.{member}";
            errors.Add(Error.Validation(code, result.ErrorMessage ?? $"{code} is invalid."));
        }

        foreach (var property in GetNestedProperties(instance.GetType()))
        {
            var value = property.GetValue(instance);
            var path = prefix is null ? property.Name : $"{prefix}.{property.Name}";

            switch (value)
            {
                case null:
                    continue;
                case IEnumerable items when value is not string:
                    var index = 0;
                    foreach (var item in items)
                    {
                        if (item is not null && IsSolutionType(item.GetType()))
                            ValidateObject(item, $"{path}[{index}]", errors, depth + 1);
                        index++;
                    }
                    break;
                default:
                    ValidateObject(value, path, errors, depth + 1);
                    break;
            }
        }
    }

    private static PropertyInfo[] GetNestedProperties(Type type) =>
        NestedProperties.GetOrAdd(type, static t => t
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetIndexParameters().Length == 0 && p.CanRead)
            .Where(p => IsSolutionType(p.PropertyType) || IsCollectionOfSolutionType(p.PropertyType))
            .ToArray());

    private static bool IsSolutionType(Type type) =>
        type is { IsClass: true } && type != typeof(string) &&
        (type.Namespace?.StartsWith(SolutionNamespace, StringComparison.Ordinal) ?? false);

    private static bool IsCollectionOfSolutionType(Type type)
    {
        if (type == typeof(string) || !typeof(IEnumerable).IsAssignableFrom(type)) return false;
        var element = type.IsArray ? type.GetElementType() : type.GetGenericArguments().FirstOrDefault();
        return element is not null && IsSolutionType(element);
    }
}
