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

/// <summary>ERP – reports / dashboard.</summary>
[Authorize(Policy = Policies.AdminOnly)]
[Route("api/admin/reports")]
public sealed class ReportsController : ApiController
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardDto>> Dashboard([FromQuery] GetDashboardQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));
}

/// <summary>Marketing – coupons.</summary>
[Authorize(Policy = Policies.AdminOnly)]
[Route("api/admin/coupons")]
public sealed class AdminCouponsController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResult<CouponDto>>> Get([FromQuery] GetCouponsQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    [HttpPost]
    public async Task<ActionResult<CouponDto>> Create(CreateCouponCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    [HttpPut("{id:int}/status")]
    public async Task<ActionResult> SetStatus(int id, SetCouponStatusCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { Id = id }, ct));
}

/// <summary>CRM – customers and roles.</summary>
[Authorize(Policy = Policies.AdminOnly)]
[Route("api/admin/customers")]
public sealed class CustomersController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResult<CustomerDto>>> Get([FromQuery] GetCustomersQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    [Authorize(Policy = Policies.SuperAdminOnly)]
    [HttpPost("roles")]
    public async Task<ActionResult> AssignRole(AssignRoleCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));
}

/// <summary>Database backups (scheduled daily + on demand).</summary>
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
