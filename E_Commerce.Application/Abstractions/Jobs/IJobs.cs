namespace E_Commerce.Application.Abstractions.Jobs;

// Background jobs are declared here (Application) and implemented in Infrastructure.
// Handlers enqueue them through IBackgroundJobService, e.g.
//   jobs.Enqueue<IOrderNotificationJob>(j => j.SendOrderConfirmationAsync(orderId));

public interface IOrderNotificationJob
{
    Task SendOrderConfirmationAsync(Guid orderId);
    Task SendOrderStatusChangedAsync(Guid orderId);
}

public interface IImageOptimizationJob
{
    /// <summary>Creates a compressed .webp copy (max width 1200px) next to the original image.</summary>
    Task OptimizeAsync(string relativePath);

    /// <summary>Converts every image that does not have a .webp copy yet.</summary>
    Task OptimizeAllAsync();
}

public interface IPaymentEventJob
{
    Task ProcessAsync(string paymentIntentId, bool succeeded, long amountInMinorUnits, string? failureReason);
}

public interface IDatabaseBackupJob
{
    Task RunAsync();
}

public interface ILowStockAlertJob
{
    Task RunAsync();
}

public interface IAccountEmailJob
{
    Task SendPasswordResetAsync(string email);
}

public interface IRefreshTokenCleanupJob
{
    Task RunAsync();
}
