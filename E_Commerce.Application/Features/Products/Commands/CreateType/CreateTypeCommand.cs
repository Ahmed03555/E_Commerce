using System.ComponentModel.DataAnnotations;
using E_Commerce.Application.Abstractions.Caching;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Products.Commands.CreateType;

public sealed record CreateTypeCommand : ICommand<TypeDto>, ICacheInvalidator
{
    [Required, StringLength(100)] public string Name { get; init; } = default!;

    IReadOnlyList<string> ICacheInvalidator.CacheTagsToInvalidate => [CacheTags.Catalog];
}
