namespace E_Commerce.Application.Common;

/// <summary>"Media" section: where images are served from (app or CDN).</summary>
public sealed class MediaSettings
{
    public const string SectionName = "Media";

    /// <summary>Public base url of the API, e.g. https://api.mystore.com</summary>
    public string BaseUrl { get; set; } = "https://localhost:7060";

    /// <summary>Optional CDN in front of /Files (e.g. https://cdn.mystore.com). Wins over BaseUrl.</summary>
    public string? CdnBaseUrl { get; set; }

    public string RequestPath { get; set; } = "/Files";
    public long MaxUploadBytes { get; set; } = 5 * 1024 * 1024;
}

/// <summary>"Payments" section.</summary>
public sealed class PaymentSettings
{
    public const string SectionName = "Stripe";

    public string SecretKey { get; set; } = string.Empty;
    public string PublishableKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string DefaultCurrency { get; set; } = "usd";
    public int TimeoutSeconds { get; set; } = 10;
}

/// <summary>"Performance" section.</summary>
public sealed class PerformanceSettings
{
    public const string SectionName = "Performance";

    /// <summary>Handlers slower than this are logged as warnings (and visible in traces).</summary>
    public int SlowRequestThresholdMs { get; set; } = 500;

    public int DefaultCacheSeconds { get; set; } = 120;
}

/// <summary>"Notifications" section.</summary>
public sealed class NotificationSettings
{
    public const string SectionName = "Notifications";

    /// <summary>Who receives low-stock alerts.</summary>
    public string AdminEmail { get; set; } = "admin@estore.com";
}
