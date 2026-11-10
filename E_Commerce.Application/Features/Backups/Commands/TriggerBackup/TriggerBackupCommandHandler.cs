using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Backups.Commands.TriggerBackup;

internal sealed class TriggerBackupCommandHandler(IBackgroundJobService jobs) : ICommandHandler<TriggerBackupCommand, string>
{
    public Task<Result<string>> Handle(TriggerBackupCommand command, CancellationToken ct) =>
        Task.FromResult(Result<string>.Ok(jobs.Enqueue<IDatabaseBackupJob>(job => job.RunAsync())));
}
