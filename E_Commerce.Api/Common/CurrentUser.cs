using System.Security.Claims;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;

namespace E_Commerce.Api.Common;

/// <summary>Reads the caller from the validated JWT. Singleton (HttpContextAccessor is AsyncLocal-based).</summary>
internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;
    public string? UserId => Principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? Principal?.FindFirstValue("sub");
    public string? Email => IsAuthenticated ? Principal!.FindFirstValue(ClaimTypes.Email) : null;
    public string? UserName => Principal?.FindFirstValue("display_name") ?? Principal?.FindFirstValue(ClaimTypes.Name);
    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;
    public bool IsAdmin => IsInRole(Roles.Admin) || IsInRole(Roles.SuperAdmin);
}
