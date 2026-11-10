namespace E_Commerce.Domain.Common;

/// <summary>
/// Entity whose create/update metadata is filled automatically by the
/// audit interceptor and whose changes are written to the AuditLogs table.
/// </summary>
public abstract class AuditableEntity<TKey> : BaseEntity<TKey>, IAuditable
{
    public DateTimeOffset CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Marker used by the infrastructure to find auditable entities without generics.</summary>
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; set; }
    string? CreatedBy { get; set; }
    DateTimeOffset? UpdatedAt { get; set; }
    string? UpdatedBy { get; set; }
}

/// <summary>Entities that are hidden instead of physically deleted.</summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTimeOffset? DeletedAt { get; }
    void SoftDelete(DateTimeOffset now);
}
