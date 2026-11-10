using System.Runtime.CompilerServices;
using System.Text.Json;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Entities.Administration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace E_Commerce.Infrastructure.Persistence.Interceptors;

/// <summary>
/// 1) Fills CreatedAt/By and UpdatedAt/By on every <see cref="IAuditable"/> entity.
/// 2) Writes an AuditLog row (with a JSON diff of changed columns) after the save succeeds,
///    so generated ids are known. Singleton: per-context state lives in a ConditionalWeakTable.
/// </summary>
internal sealed class AuditInterceptor(ICurrentUser currentUser, TimeProvider clock) : SaveChangesInterceptor
{
    private sealed record PendingAudit(EntityEntry Entry, string Action, string? Changes);

    private readonly ConditionalWeakTable<DbContext, List<PendingAudit>> _pending = new();

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Collect(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        Collect(eventData.Context);
        return base.SavingChangesAsync(eventData, result, ct);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (TakeLogs(eventData.Context) is { } context) context.SaveChanges();
        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken ct = default)
    {
        if (TakeLogs(eventData.Context) is { } context) await context.SaveChangesAsync(ct);
        return await base.SavedChangesAsync(eventData, result, ct);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        if (eventData.Context is { } context) _pending.Remove(context);
        base.SaveChangesFailed(eventData);
    }

    private void Collect(DbContext? context)
    {
        if (context is null) return;

        var now = clock.GetUtcNow();
        var user = currentUser.Email ?? "system";
        var pending = new List<PendingAudit>();

        foreach (var entry in context.ChangeTracker.Entries<IAuditable>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.CreatedBy = user;
                    pending.Add(new PendingAudit(entry, "Added", null));
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = user;
                    pending.Add(new PendingAudit(entry, "Modified", Diff(entry)));
                    break;
                case EntityState.Deleted:
                    pending.Add(new PendingAudit(entry, "Deleted", null));
                    break;
            }
        }

        if (pending.Count > 0) _pending.AddOrUpdate(context, pending);
    }

    /// <summary>Adds the AuditLog rows; returns the context if a second save is needed.</summary>
    private DbContext? TakeLogs(DbContext? context)
    {
        if (context is null || !_pending.TryGetValue(context, out var pending)) return null;
        _pending.Remove(context);

        var user = currentUser.Email ?? "system";
        var now = clock.GetUtcNow();
        foreach (var audit in pending)
        {
            context.Set<AuditLog>().Add(new AuditLog
            {
                EntityName = audit.Entry.Metadata.ClrType.Name,
                EntityId = audit.Entry.Property("Id").CurrentValue?.ToString() ?? "?",
                Action = audit.Action,
                Changes = audit.Changes,
                UserEmail = user,
                Timestamp = now,
            });
        }

        return context; // AuditLog isn't IAuditable → the second save produces no new audits (no loop).
    }

    private static string? Diff(EntityEntry entry)
    {
        var changes = entry.Properties
            .Where(p => p.IsModified && p.Metadata.Name is not ("UpdatedAt" or "UpdatedBy" or "RowVersion"))
            .ToDictionary(p => p.Metadata.Name, p => new { Old = p.OriginalValue, New = p.CurrentValue });

        return changes.Count == 0 ? null : JsonSerializer.Serialize(changes);
    }
}
