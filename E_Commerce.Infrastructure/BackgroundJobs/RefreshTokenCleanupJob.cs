using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.BackgroundJobs;

internal sealed class RefreshTokenCleanupJob(StoreIdentityDbContext db, TimeProvider clock) : IRefreshTokenCleanupJob
{
    private const int BatchSize = 5_000; // small batches: short locks, logins are not blocked

    public async Task RunAsync()
    {
        var now = clock.GetUtcNow();
        while (await db.RefreshTokens.Where(t => t.ExpiresAt < now).Take(BatchSize).ExecuteDeleteAsync() == BatchSize)
        {
        }
    }
}
