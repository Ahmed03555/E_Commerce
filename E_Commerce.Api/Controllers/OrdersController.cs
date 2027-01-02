using E_Commerce.Application.Features.Orders.Commands.Reorder;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Application.Features.Invoices;
using E_Commerce.Application.Features.Invoices.Queries.GetInvoiceByOrder;
using E_Commerce.Application.Features.Orders;
using E_Commerce.Application.Features.Orders.Commands.CancelOrder;
using E_Commerce.Application.Features.Orders.Commands.CreateOrder;
using E_Commerce.Application.Features.Orders.Queries.GetDeliveryMethods;
using E_Commerce.Application.Features.Orders.Queries.GetMyOrders;
using E_Commerce.Application.Features.Orders.Queries.GetOrderById;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers;

/// <summary>Customer orders. The buyer is ALWAYS taken from the JWT (never from the query string).</summary>
[Authorize]
[Route("api/orders")]
public sealed class OrdersController : ApiController
{
    [HttpPost]
    [ProducesResponseType<OrderDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderCommand command, CancellationToken ct) =>
        CreatedFromResult(await Sender.Send(command, ct), nameof(GetById), order => new { id = order.Id });

    [HttpGet]
    public async Task<ActionResult<PaginatedResult<OrderSummaryDto>>> GetMine([FromQuery] GetMyOrdersQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDto>> GetById(Guid id, CancellationToken ct) =>
        FromResult(await Sender.Send(new GetOrderByIdQuery(id), ct));

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult> Cancel(Guid id, CancelOrderCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { OrderId = id }, ct));

    [HttpGet("{id:guid}/invoice")]
    public async Task<ActionResult<InvoiceDto>> GetInvoice(Guid id, CancellationToken ct) =>
        FromResult(await Sender.Send(new GetInvoiceByOrderQuery(id), ct));

    [AllowAnonymous]
    [HttpGet("delivery-methods")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<ActionResult<IReadOnlyList<DeliveryMethodDto>>> GetDeliveryMethods(CancellationToken ct) =>
        FromResult(await Sender.Send(new GetDeliveryMethodsQuery(), ct));

    [HttpPost("{id:guid}/reorder")]
    public async Task<ActionResult<BasketDto>> Reorder(Guid id, ReorderCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { OrderId = id }, ct));
}
