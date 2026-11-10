using E_Commerce.Application.Abstractions.Validation;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Entities.Marketing;

namespace E_Commerce.Application.Features.Coupons.Commands.CreateCoupon;

/// <summary>Cross-field rule that DataAnnotations can't express.</summary>
internal sealed class CreateCouponCommandValidator : IValidator<CreateCouponCommand>
{
    public IEnumerable<Error> Validate(CreateCouponCommand command)
    {
        if (command.DiscountType == DiscountType.Percentage && command.Value > 100)
            yield return Error.Validation("Value", "A percentage discount cannot exceed 100.");

        if (command.ExpiresAt is { } expires && expires <= DateTimeOffset.UtcNow)
            yield return Error.Validation("ExpiresAt", "Expiry date must be in the future.");
    }
}
