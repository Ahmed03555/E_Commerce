using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Abstractions.Validation;

/// <summary>
/// Extra validation rules that DataAnnotations can't express (cross-field rules ...).
/// Every implementation is discovered automatically and run by ValidationBehavior.
/// </summary>
public interface IValidator<in T>
{
    IEnumerable<Error> Validate(T instance);
}
