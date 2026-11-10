namespace E_Commerce.Application.Common;

public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string Customer = "Customer";

    public static readonly IReadOnlyList<string> All = [SuperAdmin, Admin, Customer];
}

public static class Policies
{
    /// <summary>Admin or SuperAdmin.</summary>
    public const string AdminOnly = "AdminOnly";

    public const string SuperAdminOnly = "SuperAdminOnly";
}
