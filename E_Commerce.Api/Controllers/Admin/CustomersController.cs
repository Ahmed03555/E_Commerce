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
