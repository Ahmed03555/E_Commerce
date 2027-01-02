using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Products;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Entities.Products;
using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Application.Features.Products.Queries.GetProductsByIds;

public sealed record GetProductsByIdsQuery : IQuery<IReadOnlyList<ProductDto>>
{
    [Required, MinLength(1), MaxLength(20)] public int[] Ids { get; init; } = [];
}
