using E_Commerce.Application.Features.Products.Queries.GetProductsByIds;
using E_Commerce.Application.Features.Products.Queries.GetRelatedProducts;
using E_Commerce.Application.Features.Products.Commands.UpdateMyReview;
using E_Commerce.Application.Features.Products.Commands.DeleteMyReview;
using E_Commerce.Api.Extensions;
using E_Commerce.Application.Features.Products;
using E_Commerce.Application.Features.Products.Commands.AddProductReview;
using E_Commerce.Application.Features.Products.Queries.GetBrands;
using E_Commerce.Application.Features.Products.Queries.GetProductById;
using E_Commerce.Application.Features.Products.Queries.GetProductReviews;
using E_Commerce.Application.Features.Products.Queries.GetProducts;
using E_Commerce.Application.Features.Products.Queries.GetTypes;
using E_Commerce.Application.Features.Products.Queries.SearchProducts;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers;

/// <summary>Public catalog. Responses are cached in Redis AND marked cacheable for browsers / CDN.</summary>
[Route("api/products")]
public sealed class ProductsController : ApiController
{
    [HttpGet]
    [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Any)]
    public async Task<ActionResult<PaginatedResult<ProductDto>>> GetProducts([FromQuery] GetProductsQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    [HttpGet("{id:int}")]
    [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Any)]
    public async Task<ActionResult<ProductDto>> GetProduct(int id, CancellationToken ct) =>
        FromResult(await Sender.Send(new GetProductByIdQuery(id), ct));

    /// <summary>Autocomplete for a debounced search box: GET /api/products/search?term=jack&amp;limit=8</summary>
    [HttpGet("search")]
    [RequestTimeout(ApiServiceExtensions.FastTimeoutPolicy)]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)] // the URL (incl. query string) is the cache key for CDNs
    public async Task<ActionResult<IReadOnlyList<ProductSuggestionDto>>> Search([FromQuery] SearchProductsQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    [HttpGet("brands")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<ActionResult<IReadOnlyList<BrandDto>>> GetBrands(CancellationToken ct) =>
        FromResult(await Sender.Send(new GetBrandsQuery(), ct));

    [HttpGet("types")]
    [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)]
    public async Task<ActionResult<IReadOnlyList<TypeDto>>> GetTypes(CancellationToken ct) =>
        FromResult(await Sender.Send(new GetTypesQuery(), ct));

    [HttpGet("{id:int}/reviews")]
    public async Task<ActionResult<PaginatedResult<ReviewDto>>> GetReviews(int id, [FromQuery] GetProductReviewsQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query with { ProductId = id }, ct));

    [Authorize]
    [HttpPost("{id:int}/reviews")]
    public async Task<ActionResult<ReviewDto>> AddReview(int id, AddProductReviewCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { ProductId = id }, ct));

    [HttpGet("batch")]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetBatch([FromQuery] GetProductsByIdsQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    [HttpGet("{id:int}/related")]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetRelated(int id, [FromQuery] GetRelatedProductsQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query with { ProductId = id }, ct));

    [Authorize]
    [HttpPut("{id:int}/reviews/mine")]
    public async Task<ActionResult<ReviewDto>> UpdateMyReview(int id, UpdateMyReviewCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { ProductId = id }, ct));

    [Authorize]
    [HttpDelete("{id:int}/reviews/mine")]
    public async Task<ActionResult> DeleteMyReview(int id, CancellationToken ct) =>
        FromResult(await Sender.Send(new DeleteMyReviewCommand(id), ct));
}
