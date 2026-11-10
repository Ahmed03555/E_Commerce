using E_Commerce.Domain.Common;

namespace E_Commerce.Application.Features.Basket;

internal static class BasketErrors
{
    public static Error NotFound(string id) => Error.NotFound("Basket.NotFound", $"Basket '{id}' was not found.");
    public static readonly Error Empty = Error.Validation("Basket.Empty", "The basket is empty.");
    public static readonly Error SaveFailed = Error.Failure("Basket.SaveFailed", "The basket could not be saved.");
    public static readonly Error DeliveryMethodRequired =
        Error.Validation("Basket.DeliveryMethodRequired", "Choose a delivery method first.");
}
