using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Purchasing;

public class Supplier : AuditableEntity<int>
{
    public string Name { get; set; } = default!;
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
}
