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

[Authorize(Policy = Policies.AdminOnly)]
[Route("api/admin/reports")]
public sealed class ReportsController : ApiController
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardDto>> Dashboard([FromQuery] GetDashboardQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));
}
