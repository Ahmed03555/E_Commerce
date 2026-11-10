using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.PurchaseOrders.Commands.CreatePurchaseOrder;

/// <summary>Admin: create a draft purchase order for a supplier.</summary>
public sealed record CreatePurchaseOrderCommand : ICommand<PurchaseOrderDto>
{
    [Range(1, int.MaxValue)] public int SupplierId { get; init; }
    public DateTimeOffset? ExpectedDeliveryDate { get; init; }
    [StringLength(500)] public string? Notes { get; init; }

    [MinLength(1, ErrorMessage = "At least one line is required.")]
    public List<PurchaseOrderLineInput> Items { get; init; } = [];
}
