using E_Commerce.Domain.Entities.Administration;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Application.Features.Backups;

public sealed record BackupRecordDto(long Id, string DatabaseName, string FilePath, bool Succeeded, string? Error, long DurationMs, DateTimeOffset CreatedAt);

internal sealed class BackupsPageSpecification : Specification<BackupRecord>
{
    public BackupsPageSpecification() { }

    public BackupsPageSpecification(int pageIndex, int pageSize)
    {
        AddOrderByDescending(b => b.CreatedAt);
        ApplyPaging(pageIndex, pageSize);
    }
}
