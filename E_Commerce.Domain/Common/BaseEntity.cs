namespace E_Commerce.Domain.Common;

/// <summary>Root type for every persisted entity.</summary>
public abstract class BaseEntity<TKey>
{
    public TKey Id { get; set; } = default!;
}
