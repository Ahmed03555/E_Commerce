using System.Diagnostics;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers;

/// <summary>
/// Base for every controller: controllers only translate HTTP ↔ commands/queries,
/// and ALL Result → HTTP mapping lives here (no duplicated error-handling code).
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiController : ControllerBase
{
    private ISender? _sender;

    protected ISender Sender => _sender ??= HttpContext.RequestServices.GetRequiredService<ISender>();

    /// <summary>200 with the value, or a ProblemDetails error.</summary>
    protected ActionResult<T> FromResult<T>(Result<T> result) =>
        result.IsSuccess ? Ok(result.Value) : ToProblem(result.Errors);

    /// <summary>204 No Content, or a ProblemDetails error.</summary>
    protected ActionResult FromResult(Result result) =>
        result.IsSuccess ? NoContent() : ToProblem(result.Errors);

    /// <summary>201 Created with a Location header, or a ProblemDetails error.</summary>
    protected ActionResult<T> CreatedFromResult<T>(Result<T> result, string actionName, Func<T, object> routeValues) =>
        result.IsSuccess
            ? CreatedAtAction(actionName, routeValues(result.Value), result.Value)
            : ToProblem(result.Errors);

    internal static ObjectResult ToProblem(IReadOnlyList<Error> errors)
    {
        var first = errors[0];
        var status = first.ErrorType switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized or ErrorType.InvalidCredential => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError,
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title = first.Code,
            Detail = first.Description,
            Type = $"https://httpstatuses.io/{status}",
        };
        problem.Extensions["errors"] = errors.Select(e => new { e.Code, e.Description }).ToArray();
        problem.Extensions["traceId"] = Activity.Current?.TraceId.ToString();

        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }
}
