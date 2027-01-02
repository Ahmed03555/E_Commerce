using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Basket;

internal static class BasketErrors
{
    public static Error NotFound(string id) => Error.NotFound("Basket.NotFound", $"Basket '{id}' was not found.");
    public static readonly Error Busy = Error.Conflict("Basket.Busy", "The basket is being changed. Try again.");
    public static readonly Error ItemNotFound = Error.NotFound("Basket.ItemNotFound", "The product is not in the basket.");
    public static readonly Error TooManyLines = Error.Validation("Basket.TooManyLines", "The basket is full.");
    public static readonly Error OutOfStock = Error.Conflict("Basket.OutOfStock", "Not enough stock for this quantity.");
    public static readonly Error Empty = Error.Validation("Basket.Empty", "The basket is empty.");
    public static readonly Error SaveFailed = Error.Failure("Basket.SaveFailed", "The basket could not be saved.");
    public static readonly Error DeliveryMethodRequired =
        Error.Validation("Basket.DeliveryMethodRequired", "Choose a delivery method first.");
}
