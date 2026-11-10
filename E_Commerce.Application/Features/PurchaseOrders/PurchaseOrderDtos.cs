using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using E_Commerce.Domain.Entities.Purchasing;

namespace E_Commerce.Application.Features.PurchaseOrders;

public sealed record PurchaseOrderDto(
    int Id,
    int SupplierId,
    string SupplierName,
    PurchaseOrderStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpectedDeliveryDate,
    DateTimeOffset? ReceivedAt,
    string? Notes,
    decimal TotalCost,
    IReadOnlyList<PurchaseOrderItemDto> Items);

public sealed record PurchaseOrderItemDto(int ProductId, string ProductName, int Quantity, decimal UnitCost);

public sealed record PurchaseOrderSummaryDto(
    int Id, string SupplierName, PurchaseOrderStatus Status, DateTimeOffset CreatedAt, decimal TotalCost, int ItemsCount);

public sealed record PurchaseOrderLineInput
{
    [Range(1, int.MaxValue)] public int ProductId { get; init; }
    [Range(1, 1_000_000)] public int Quantity { get; init; }
    [Range(0, 1_000_000)] public decimal UnitCost { get; init; }
}

internal static class PurchaseOrderProjections
{
    public static readonly Expression<Func<PurchaseOrder, PurchaseOrderDto>> ToDto = po => new PurchaseOrderDto(
        po.Id,
        po.SupplierId,
        po.Supplier.Name,
        po.Status,
        po.CreatedAt,
        po.ExpectedDeliveryDate,
        po.ReceivedAt,
        po.Notes,
        po.Items.Sum(i => i.UnitCost * i.Quantity),
        po.Items.Select(i => new PurchaseOrderItemDto(i.ProductId, i.ProductName, i.Quantity, i.UnitCost)).ToList());

    public static readonly Expression<Func<PurchaseOrder, PurchaseOrderSummaryDto>> ToSummary = po => new PurchaseOrderSummaryDto(
        po.Id,
        po.Supplier.Name,
        po.Status,
        po.CreatedAt,
        po.Items.Sum(i => i.UnitCost * i.Quantity),
        po.Items.Count);
}
