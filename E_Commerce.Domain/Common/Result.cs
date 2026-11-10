namespace E_Commerce.Domain.Common;

/// <summary>
/// Result pattern: every command / query returns success or a list of errors
/// instead of throwing exceptions for expected business failures.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, IReadOnlyList<Error> errors)
    {
        if (isSuccess && errors.Count > 0)
            throw new InvalidOperationException("A successful result cannot contain errors.");
        if (!isSuccess && errors.Count == 0)
            throw new InvalidOperationException("A failed result must contain at least one error.");

        IsSuccess = isSuccess;
        Errors = errors;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public IReadOnlyList<Error> Errors { get; }

    /// <summary>First error (handy for mapping to a status code).</summary>
    public Error FirstError => Errors.Count > 0 ? Errors[0] : throw new InvalidOperationException("Result has no errors.");

    public static Result Ok() => new(true, Array.Empty<Error>());
    public static Result Fail(Error error) => new(false, [error]);
    public static Result Fail(IReadOnlyList<Error> errors) => new(false, errors);

    public static implicit operator Result(Error error) => Fail(error);
}

public sealed class Result<TValue> : Result
{
    private readonly TValue? _value;

    private Result(TValue value) : base(true, Array.Empty<Error>()) => _value = value;
    private Result(IReadOnlyList<Error> errors) : base(false, errors) { }

    /// <summary>The value of a successful result. Throws if accessed on a failure.</summary>
    public TValue Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access the value of a failed result.");

    public static Result<TValue> Ok(TValue value) => new(value);
    public static new Result<TValue> Fail(Error error) => new([error]);
    public static new Result<TValue> Fail(IReadOnlyList<Error> errors) => new(errors);

    // Lets handlers simply `return dto;` or `return Error.NotFound(...);`
    public static implicit operator Result<TValue>(TValue value) => Ok(value);
    public static implicit operator Result<TValue>(Error error) => Fail(error);
}
