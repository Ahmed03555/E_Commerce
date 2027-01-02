using E_Commerce.Application.Features.Products.Commands.UpdateBrand;
using E_Commerce.Application.Features.Products.Commands.DeleteBrand;
using E_Commerce.Application.Features.Products.Commands.UpdateType;
using E_Commerce.Application.Features.Products.Commands.DeleteType;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Products;
using E_Commerce.Application.Features.Products.Commands.CreateBrand;
using E_Commerce.Application.Features.Products.Commands.CreateProduct;
using E_Commerce.Application.Features.Products.Commands.CreateType;
using E_Commerce.Application.Features.Products.Commands.DeleteProduct;
using E_Commerce.Application.Features.Products.Commands.UpdateProduct;
using E_Commerce.Application.Features.Products.Commands.UploadProductImage;
using E_Commerce.Application.Features.Products.Queries.GetAdminProducts;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers.Admin;

/// <summary>Back-office catalog management.</summary>
[Authorize(Policy = Policies.AdminOnly)]
[Route("api/admin/products")]
public sealed class AdminProductsController : ApiController
{
    [HttpGet]
    public async Task<ActionResult<PaginatedResult<AdminProductDto>>> Get([FromQuery] GetAdminProductsQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));

    [HttpPost]
    public async Task<ActionResult<int>> Create(CreateProductCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult> Update(int id, UpdateProductCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { Id = id }, ct));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id, CancellationToken ct) =>
        FromResult(await Sender.Send(new DeleteProductCommand(id), ct));

    /// <summary>multipart/form-data with a "file" field (jpg, png, webp, avif – max 5 MB).</summary>
    [HttpPost("{id:int}/image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<string>> UploadImage(int id, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return FromResult(await Sender.Send(new UploadProductImageCommand(id, stream, file.FileName, file.Length), ct));
    }

    [HttpPost("brands")]
    public async Task<ActionResult<BrandDto>> CreateBrand(CreateBrandCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    [HttpPost("types")]
    public async Task<ActionResult<TypeDto>> CreateType(CreateTypeCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    [HttpPut("brands/{id:int}")]
    public async Task<ActionResult<BrandDto>> UpdateBrand(int id, UpdateBrandCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { Id = id }, ct));

    [HttpDelete("brands/{id:int}")]
    public async Task<ActionResult> DeleteBrand(int id, CancellationToken ct) =>
        FromResult(await Sender.Send(new DeleteBrandCommand(id), ct));

    [HttpPut("types/{id:int}")]
    public async Task<ActionResult<TypeDto>> UpdateType(int id, UpdateTypeCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command with { Id = id }, ct));

    [HttpDelete("types/{id:int}")]
    public async Task<ActionResult> DeleteType(int id, CancellationToken ct) =>
        FromResult(await Sender.Send(new DeleteTypeCommand(id), ct));
}
