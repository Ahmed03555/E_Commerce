using System.Text.Json.Serialization;
using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.PurchaseOrders.Commands.ChangePurchaseOrderStatus;

public enum PurchaseOrderAction
{
    /// <summary>Draft → Ordered (sent to the supplier).</summary>
    Submit = 0,

    /// <summary>Goods arrived → stock increases for every line.</summary>
    Receive = 1,

    Cancel = 2,
}

public sealed record ChangePurchaseOrderStatusCommand : ICommand, ICacheInvalidator
{
    [JsonIgnore] public int Id { get; init; }
    public PurchaseOrderAction Action { get; init; }

    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Products];
}
