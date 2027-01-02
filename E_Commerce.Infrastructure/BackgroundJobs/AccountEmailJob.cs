using System.Net;
using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace E_Commerce.Infrastructure.BackgroundJobs;

/// <summary>The token is created here, so it is never stored in the job queue.</summary>
internal sealed class AccountEmailJob(
    IIdentityService identity,
    IEmailSender email,
    IConfiguration configuration,
    ILogger<AccountEmailJob> logger) : IAccountEmailJob
{
    public async Task SendPasswordResetAsync(string address)
    {
        var page = configuration["Frontend:ResetPasswordUrl"];
        if (string.IsNullOrWhiteSpace(page))
        {
            logger.LogWarning("Frontend:ResetPasswordUrl is not set; no reset e-mail was sent.");
            return;
        }

        var token = await identity.CreatePasswordResetTokenAsync(address);
        if (token is null) return;

        var link = $"{page}?email={Uri.EscapeDataString(address)}&token={Uri.EscapeDataString(token)}";
        await email.SendAsync(address, "Reset your password",
            $"<p><a href=\"{WebUtility.HtmlEncode(link)}\">Choose a new password</a> (valid for one hour).</p>");
    }
}
