using E_Commerce.Application.Common;
using Hangfire.Dashboard;

namespace E_Commerce.Api.Common;

/// <summary>Jobs dashboard (/hangfire): open in Development, admins only elsewhere.</summary>
internal sealed class HangfireDashboardAuthorizationFilter(IWebHostEnvironment environment) : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        if (environment.IsDevelopment()) return true;

        var user = context.GetHttpContext().User;
        return user.Identity?.IsAuthenticated == true && (user.IsInRole(Roles.Admin) || user.IsInRole(Roles.SuperAdmin));
    }
}
