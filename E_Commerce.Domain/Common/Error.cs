namespace E_Commerce.Domain.Common;

/// <summary>
/// A typed, serializable error. The <see cref="ErrorType"/> decides the HTTP status code
/// in the API layer, so handlers never deal with HTTP concerns.
/// </summary>
public sealed record Error(string Code, string Description, ErrorType ErrorType = ErrorType.Failure)
{
    public static Error Failure(string code = "General.Failure", string description = "A failure has occurred.")
        => new(code, description, ErrorType.Failure);

    public static Error Validation(string code = "General.Validation", string description = "A validation error has occurred.")
        => new(code, description, ErrorType.Validation);

    public static Error NotFound(string code = "General.NotFound", string description = "The requested resource was not found.")
        => new(code, description, ErrorType.NotFound);

    public static Error Conflict(string code = "General.Conflict", string description = "A conflict has occurred.")
        => new(code, description, ErrorType.Conflict);

    public static Error Unauthorized(string code = "General.Unauthorized", string description = "You are not authorized.")
        => new(code, description, ErrorType.Unauthorized);

    public static Error Forbidden(string code = "General.Forbidden", string description = "You do not have permission to do this.")
        => new(code, description, ErrorType.Forbidden);

    public static Error InvalidCredential(string code = "Auth.InvalidCredentials", string description = "Invalid email or password.")
        => new(code, description, ErrorType.InvalidCredential);
}

public enum ErrorType
{
    Failure = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Unauthorized = 4,
    Forbidden = 5,
    InvalidCredential = 6,
}
