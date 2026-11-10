using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Administration;

namespace E_Commerce.Application.Features.Backups.Queries.GetBackups;

internal sealed class GetBackupsQueryHandler(IReadRepository<BackupRecord> backups)
    : IQueryHandler<GetBackupsQuery, PaginatedResult<BackupRecordDto>>
{
    public async Task<Result<PaginatedResult<BackupRecordDto>>> Handle(GetBackupsQuery query, CancellationToken ct)
    {
        var pageTask = backups.ListAsync(
            new BackupsPageSpecification(query.PageIndex, query.PageSize),
            b => new BackupRecordDto(b.Id, b.DatabaseName, b.FilePath, b.Succeeded, b.Error, b.DurationMs, b.CreatedAt), ct);
        var countTask = backups.CountAsync(new BackupsPageSpecification(), ct);

        await Task.WhenAll(pageTask, countTask);
        return new PaginatedResult<BackupRecordDto>(pageTask.Result, countTask.Result, query.PageIndex, query.PageSize);
    }
}
