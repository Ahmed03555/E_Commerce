using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Entities.Administration;

/// <summary>History of database backups taken by the scheduled backup job.</summary>
public class BackupRecord : BaseEntity<long>
{
    public string DatabaseName { get; set; } = default!;
    public string FilePath { get; set; } = default!;
    public bool Succeeded { get; set; }
    public string? Error { get; set; }
    public long DurationMs { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
