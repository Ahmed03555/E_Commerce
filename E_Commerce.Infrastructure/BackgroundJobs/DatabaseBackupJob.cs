using System.Diagnostics;
using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Domain.Entities.Administration;
using E_Commerce.Infrastructure.Persistence;
using Hangfire;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace E_Commerce.Infrastructure.BackgroundJobs;

public sealed class BackupSettings
{
    public const string SectionName = "Backup";

    public bool Enabled { get; set; } = true;

    /// <summary>Folder ON THE SQL SERVER machine/container (e.g. /var/opt/mssql/backup or C:\Backups).</summary>
    public string Directory { get; set; } = "/var/opt/mssql/backup";

    /// <summary>Hangfire cron (UTC). Default: every day at 02:00.</summary>
    public string Cron { get; set; } = "0 2 * * *";

    /// <summary>Delete .bak files older than this (only if the folder is also visible to the app).</summary>
    public int RetentionDays { get; set; } = 14;

    /// <summary>Not supported by SQL Server Express – enable on Standard/Enterprise.</summary>
    public bool Compression { get; set; }

    public string[] ConnectionStringNames { get; set; } = ["DefaultConnection", "IdentityConnection"];
}

/// <summary>
/// Scheduled full backup of the store + identity databases (BACKUP DATABASE ... TO DISK),
/// with history in the BackupRecords table and retention clean-up.
/// </summary>
internal sealed class DatabaseBackupJob(
    IConfiguration configuration,
    IOptions<BackupSettings> options,
    IDbContextFactory<StoreDbContext> factory,
    TimeProvider clock,
    ILogger<DatabaseBackupJob> logger) : IDatabaseBackupJob
{
    [DisableConcurrentExecution(timeoutInSeconds: 3600)] // one backup at a time across ALL instances
    [AutomaticRetry(Attempts = 2)]
    public async Task RunAsync()
    {
        var settings = options.Value;
        var records = new List<BackupRecord>();

        foreach (var name in settings.ConnectionStringNames)
        {
            var connectionString = configuration.GetConnectionString(name);
            if (string.IsNullOrWhiteSpace(connectionString)) continue;

            records.Add(await BackupAsync(connectionString, settings));
        }

        await using (var db = await factory.CreateDbContextAsync())
        {
            db.BackupRecords.AddRange(records);
            await db.SaveChangesAsync();
        }

        CleanUpOldFiles(settings);

        if (records.Any(r => !r.Succeeded))
            throw new InvalidOperationException("At least one database backup failed (see BackupRecords)."); // → retry + visible in dashboard
    }

    private async Task<BackupRecord> BackupAsync(string connectionString, BackupSettings settings)
    {
        var database = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        var now = clock.GetUtcNow();
        var separator = settings.Directory.Contains('\\') ? "\\" : "/";
        var path = $"{settings.Directory.TrimEnd('/', '\\')}{separator}{database}_{now:yyyyMMdd_HHmmss}.bak";
        var stopwatch = Stopwatch.StartNew();

        var record = new BackupRecord { DatabaseName = database, FilePath = path, CreatedAt = now };
        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandTimeout = 3600;
            command.CommandText =
                $"BACKUP DATABASE [{database.Replace("]", "]]")}] TO DISK = @path WITH INIT, CHECKSUM, NAME = @name{(settings.Compression ? ", COMPRESSION" : "")};";
            command.Parameters.AddWithValue("@path", path);
            command.Parameters.AddWithValue("@name", $"{database} full backup {now:u}");
            await command.ExecuteNonQueryAsync();

            record.Succeeded = true;
            logger.LogInformation("Backup of {Database} written to {Path}", database, path);
        }
        catch (SqlException ex)
        {
            record.Error = ex.Message;
            logger.LogError(ex, "Backup of {Database} failed", database);
        }

        record.DurationMs = stopwatch.ElapsedMilliseconds;
        return record;
    }

    private void CleanUpOldFiles(BackupSettings settings)
    {
        if (settings.RetentionDays <= 0 || !System.IO.Directory.Exists(settings.Directory)) return;

        var limit = clock.GetUtcNow().UtcDateTime.AddDays(-settings.RetentionDays);
        foreach (var file in System.IO.Directory.EnumerateFiles(settings.Directory, "*.bak"))
        {
            if (File.GetLastWriteTimeUtc(file) >= limit) continue;
            try { File.Delete(file); }
            catch (IOException ex) { logger.LogWarning(ex, "Could not delete old backup {File}", file); }
        }
    }
}
