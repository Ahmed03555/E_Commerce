using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Administration;

/// <summary>Who changed what and when (written automatically by the audit interceptor).</summary>
public class AuditLog : BaseEntity<long>
{
    public string EntityName { get; set; } = default!;
    public string EntityId { get; set; } = default!;
    public string Action { get; set; } = default!; // Added / Modified / Deleted
    public string? Changes { get; set; }           // JSON of changed columns
    public string? UserEmail { get; set; }
    public DateTimeOffset Timestamp { get; set; }
}
