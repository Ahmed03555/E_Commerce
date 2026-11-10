using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;

namespace E_Commerce.Application.Features.Products.Queries.SearchProducts;

internal sealed class SearchProductsQueryHandler(IReadRepository<Product> products, IImageUrlBuilder urls)
    : IQueryHandler<SearchProductsQuery, IReadOnlyList<ProductSuggestionDto>>
{
    private const int MinimumTermLength = 2;

    public async Task<Result<IReadOnlyList<ProductSuggestionDto>>> Handle(SearchProductsQuery query, CancellationToken ct)
    {
        var term = query.Term.Trim();
        if (term.Length < MinimumTermLength)
            return Result<IReadOnlyList<ProductSuggestionDto>>.Ok(Array.Empty<ProductSuggestionDto>());

        // 1) Prefix match first (uses the Name index → fastest and most relevant).
        var suggestions = (await products.ListAsync(
            new ProductNameStartsWithSpecification(term, query.Limit), ProductProjections.ToSuggestion, ct)).ToList();

        // 2) Fill remaining slots with "contains" matches only if needed.
        if (suggestions.Count < query.Limit)
        {
            var found = suggestions.Select(s => s.Id).ToList();
            suggestions.AddRange(await products.ListAsync(
                new ProductNameContainsSpecification(term, found, query.Limit - suggestions.Count),
                ProductProjections.ToSuggestion, ct));
        }

        return Result<IReadOnlyList<ProductSuggestionDto>>.Ok(
            suggestions.Select(s => s with { PictureUrl = urls.Build(s.PictureUrl) }).ToList());
    }
}
