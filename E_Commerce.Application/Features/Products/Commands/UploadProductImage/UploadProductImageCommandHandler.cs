using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;
using Microsoft.Extensions.Options;

namespace E_Commerce.Application.Features.Products.Commands.UploadProductImage;

internal sealed class UploadProductImageCommandHandler(
    IUnitOfWork unitOfWork,
    IFileStorage storage,
    IBackgroundJobService jobs,
    IImageUrlBuilder urls,
    IOptions<MediaSettings> media)
    : ICommandHandler<UploadProductImageCommand, string>
{
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".avif" };

    public async Task<Result<string>> Handle(UploadProductImageCommand command, CancellationToken ct)
    {
        var extension = Path.GetExtension(command.FileName);
        if (!AllowedExtensions.Contains(extension))
            return ProductErrors.InvalidImage($"Allowed formats: {string.Join(", ", AllowedExtensions)}.");
        if (command.Length <= 0 || command.Length > media.Value.MaxUploadBytes)
            return ProductErrors.InvalidImage($"Image must be between 1 byte and {media.Value.MaxUploadBytes / 1024 / 1024} MB.");

        if (!await ImageSignature.MatchesAsync(command.Content, extension, ct))
            return ProductErrors.InvalidImage("The file content is not a valid image of that type.");

        var product = await unitOfWork.Repository<Product, int>().FirstOrDefaultAsync(
            new ProductByIdSpecification(command.ProductId, activeOnly: false, tracking: true), ct);
        if (product is null) return ProductErrors.NotFound(command.ProductId);

        var relativePath = await storage.SaveAsync(command.Content, command.FileName, "Images/Products", ct);
        product.PictureUrl = relativePath;
        await unitOfWork.SaveChangesAsync(ct);

        // Slow CPU work (decode / resize / encode WebP) → background queue.
        jobs.Enqueue<IImageOptimizationJob>(job => job.OptimizeAsync(relativePath));

        return urls.Build(relativePath);
    }
}
