using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Inventory;
using E_Commerce.Application.Features.Inventory.Commands.AdjustStock;
using E_Commerce.Application.Features.Inventory.Queries.GetLowStock;
using E_Commerce.Application.Features.Inventory.Queries.GetStockMovements;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers.Admin;

/// <summary>ERP – inventory (stock levels, manual adjustments, stock ledger).</summary>
[Authorize(Policy = Policies.AdminOnly)]
[Route("api/admin/inventory")]
public sealed class InventoryController : ApiController
{
    [HttpGet("low-stock")]
    public async Task<ActionResult<IReadOnlyList<LowStockItemDto>>> LowStock(CancellationToken ct) =>
        FromResult(await Sender.Send(new GetLowStockQuery(), ct));

    [HttpGet("movements")]
    public async Task<ActionResult<PaginatedResult<StockMovementDto>>> Movements([FromQuery] GetStockMovementsQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    /// <summary>{ "quantity": -3, "reason": "Damaged items" } → returns the new stock level.</summary>
    [HttpPost("products/{productId:int}/adjust")]
    public async Task<ActionResult<int>> Adjust(int productId, AdjustStockCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { ProductId = productId }, ct));
}
