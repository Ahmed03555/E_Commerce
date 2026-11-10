using System.Linq.Expressions;
using E_Commerce.Application.Abstractions.Services;
using Hangfire;

namespace E_Commerce.Infrastructure.BackgroundJobs;

/// <summary>
/// Persistent job queue backed by SQL Server (Hangfire): jobs survive restarts, are retried
/// automatically with back-off, and are shared by ALL app instances (any instance can run any job).
/// </summary>
internal sealed class HangfireJobService(IBackgroundJobClient client) : IBackgroundJobService
{
    public string Enqueue<TJob>(Expression<Func<TJob, Task>> job) => client.Enqueue(job);

    public string Schedule<TJob>(Expression<Func<TJob, Task>> job, TimeSpan delay) => client.Schedule(job, delay);
}
