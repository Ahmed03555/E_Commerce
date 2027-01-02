using E_Commerce.Application.Abstractions.Jobs;
using Hangfire.Common;
using Hangfire.States;

namespace E_Commerce.Infrastructure.BackgroundJobs;

/// <summary>
/// One queue per kind of work, so slow CPU jobs (images, backups) can run on a separate worker and
/// never delay payments or compete with API requests. Queue names must be lowercase.
/// </summary>
internal static class JobQueues
{
    public static readonly string[] All = ["default", "payments", "emails", "images", "maintenance"];

    public static string For(Type jobType)
    {
        if (jobType == typeof(IPaymentEventJob)) return "payments";
        if (jobType == typeof(IOrderNotificationJob) || jobType == typeof(IAccountEmailJob)) return "emails";
        if (jobType == typeof(IImageOptimizationJob)) return "images";
        if (jobType == typeof(IDatabaseBackupJob) || jobType == typeof(DatabaseBackupJob) ||
            jobType == typeof(ILowStockAlertJob) || jobType == typeof(IRefreshTokenCleanupJob)) return "maintenance";
        return "default";
    }
}

/// <summary>Applied on every enqueue, retry and recurring trigger.</summary>
internal sealed class QueueByJobFilter : JobFilterAttribute, IElectStateFilter
{
    public void OnStateElection(ElectStateContext context)
    {
        if (context.CandidateState is EnqueuedState enqueued)
            enqueued.Queue = JobQueues.For(context.BackgroundJob.Job.Type);
    }
}
