using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Orders;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Commands.SaveDeliveryMethod;

/// <summary>Id = null creates, otherwise updates.</summary>
public sealed record SaveDeliveryMethodCommand([property: Required] DeliveryMethodInput Input, int? Id = null)
    : ICommand<DeliveryMethodDto>, ICacheInvalidator
{
    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Catalog];
}
