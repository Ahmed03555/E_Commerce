using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Backups.Queries.GetBackups;

public sealed record GetBackupsQuery : PagedQuery, IQuery<PaginatedResult<BackupRecordDto>>;
