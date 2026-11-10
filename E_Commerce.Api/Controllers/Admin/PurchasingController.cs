using E_Commerce.Application.Common;
using E_Commerce.Application.Features.PurchaseOrders;
using E_Commerce.Application.Features.PurchaseOrders.Commands.ChangePurchaseOrderStatus;
using E_Commerce.Application.Features.PurchaseOrders.Commands.CreatePurchaseOrder;
using E_Commerce.Application.Features.PurchaseOrders.Queries.GetPurchaseOrderById;
using E_Commerce.Application.Features.PurchaseOrders.Queries.GetPurchaseOrders;
using E_Commerce.Application.Features.Suppliers;
using E_Commerce.Application.Features.Suppliers.Commands.CreateSupplier;
using E_Commerce.Application.Features.Suppliers.Commands.UpdateSupplier;
using E_Commerce.Application.Features.Suppliers.Queries.GetSupplierById;
using E_Commerce.Application.Features.Suppliers.Queries.GetSuppliers;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers.Admin;

/// <summary>ERP – suppliers.</summary>
[Authorize(Policy = Policies.AdminOnly)]
[Route("api/admin/suppliers")]
public sealed class SuppliersController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResult<SupplierDto>>> Get([FromQuery] GetSuppliersQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SupplierDto>> GetById(int id, CancellationToken ct) =>
        FromResult(await Sender.Send(new GetSupplierByIdQuery(id), ct));

    [HttpPost]
    public async Task<ActionResult<SupplierDto>> Create(CreateSupplierCommand command, CancellationToken ct) =>
        CreatedFromResult(await Sender.Send(command, ct), nameof(GetById), s => new { id = s.Id });

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SupplierDto>> Update(int id, UpdateSupplierCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { Id = id }, ct));
}

/// <summary>ERP – purchase orders (Draft → Ordered → Received → stock in).</summary>
[Authorize(Policy = Policies.AdminOnly)]
[Route("api/admin/purchase-orders")]
public sealed class PurchaseOrdersController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResult<PurchaseOrderSummaryDto>>> Get([FromQuery] GetPurchaseOrdersQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PurchaseOrderDto>> GetById(int id, CancellationToken ct) =>
        FromResult(await Sender.Send(new GetPurchaseOrderByIdQuery(id), ct));

    [HttpPost]
    public async Task<ActionResult<PurchaseOrderDto>> Create(CreatePurchaseOrderCommand command, CancellationToken ct) =>
        CreatedFromResult(await Sender.Send(command, ct), nameof(GetById), po => new { id = po.Id });

    /// <summary>{ "action": "Submit" | "Receive" | "Cancel" }</summary>
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult> ChangeStatus(int id, ChangePurchaseOrderStatusCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { Id = id }, ct));
}
