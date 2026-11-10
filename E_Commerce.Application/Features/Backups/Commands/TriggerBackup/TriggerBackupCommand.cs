using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Backups.Commands.TriggerBackup;

/// <summary>Admin: take a backup NOW (runs in the background job queue; returns the job id).</summary>
public sealed record TriggerBackupCommand : ICommand<string>;
