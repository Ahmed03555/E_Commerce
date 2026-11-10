using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Orders;
using E_Commerce.Application.Features.Orders.Commands.RefundOrder;
using E_Commerce.Application.Features.Orders.Commands.UpdateOrderStatus;
using E_Commerce.Application.Features.Orders.Queries.GetAllOrders;
using E_Commerce.Application.Features.Orders.Queries.GetOrderById;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers.Admin;

/// <summary>Sales / fulfilment back-office.</summary>
[Authorize(Policy = Policies.AdminOnly)]
[Route("api/admin/orders")]
public sealed class AdminOrdersController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResult<OrderSummaryDto>>> Get([FromQuery] GetAllOrdersQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDto>> GetById(Guid id, CancellationToken ct) =>
        FromResult(await Sender.Send(new GetOrderByIdQuery(id), ct));

    /// <summary>{ "action": "StartProcessing" | "Ship" | "Deliver", "trackingNumber": "..." }</summary>
    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult> UpdateStatus(Guid id, UpdateOrderStatusCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { OrderId = id }, ct));

    [HttpPost("{id:guid}/refund")]
    public async Task<ActionResult> Refund(Guid id, RefundOrderCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { OrderId = id }, ct));
}
