using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Backups;
using E_Commerce.Application.Features.Backups.Commands.TriggerBackup;
using E_Commerce.Application.Features.Backups.Queries.GetBackups;
using E_Commerce.Application.Features.Coupons;
using E_Commerce.Application.Features.Coupons.Commands.CreateCoupon;
using E_Commerce.Application.Features.Coupons.Commands.SetCouponStatus;
using E_Commerce.Application.Features.Coupons.Queries.GetCoupons;
using E_Commerce.Application.Features.Customers;
using E_Commerce.Application.Features.Customers.Commands.AssignRole;
using E_Commerce.Application.Features.Customers.Queries.GetCustomers;
using E_Commerce.Application.Features.Reports;
using E_Commerce.Application.Features.Reports.Queries.GetDashboard;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers.Admin;

[Authorize(Policy = Policies.SuperAdminOnly)]
[Route("api/admin/backups")]
public sealed class BackupsController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResult<BackupRecordDto>>> Get([FromQuery] GetBackupsQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    /// <summary>Queues a backup now; returns the background job id (see /hangfire).</summary>
    [HttpPost]
    public async Task<ActionResult<string>> Trigger(CancellationToken ct) =>
        FromResult(await Sender.Send(new TriggerBackupCommand(), ct));
}
