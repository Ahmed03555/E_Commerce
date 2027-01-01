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
