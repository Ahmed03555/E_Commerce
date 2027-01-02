using Microsoft.Extensions.Logging;
using E_Commerce.Application.Abstractions.Jobs;
using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Abstractions.Services;
using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Basket;
using E_Commerce.Application.Features.Coupons.Specifications;
using E_Commerce.Application.Features.Orders.Services;
using E_Commerce.Application.Features.Orders.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Marketing;
using E_Commerce.Domain.Entities.Orders;

namespace E_Commerce.Application.Features.Orders.Commands.CreateOrder;

/// <summary>
/// Checkout flow:
/// 1. load basket (Redis) → 2. price it from the DB (parallel reads)
/// 3. ONE transaction: atomic stock reservation + coupon usage + order insert
/// 4. after commit: clear basket, enqueue confirmation e-mail (background job).
/// </summary>
internal sealed class CreateOrderCommandHandler(
    IBasketRepository baskets,
    IUnitOfWork unitOfWork,
    IReadRepository<Order> orders,
    OrderPricingService pricing,
    OrderStockService stock,
    IBackgroundJobService jobs,
    ICouponRedemption coupons,
    ICurrentUser currentUser,
    IImageUrlBuilder urls,
    ILogger<CreateOrderCommandHandler> logger)
    : ICommandHandler<CreateOrderCommand, OrderDto>
{
    public async Task<Result<OrderDto>> Handle(CreateOrderCommand command, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        await using var checkoutLock = await baskets.TryLockCheckoutAsync(command.BasketId, ct);
        if (checkoutLock is null) return OrderErrors.CheckoutInProgress;

        var basket = await baskets.GetAsync(command.BasketId, ct);
        if (basket is null) return BasketErrors.NotFound(command.BasketId);

        if (command.PaymentMethod == PaymentMethod.Card)
        {
            if (string.IsNullOrEmpty(basket.PaymentIntentId)) return OrderErrors.PaymentIntentRequired;

            // Idempotency: the client retried checkout → return the order that already exists.
            var existing = await orders.FirstOrDefaultAsync(
                new OrderByPaymentIntentSpecification(basket.PaymentIntentId), o => new { o.Id, o.BuyerEmail }, ct);
            if (existing is not null)
            {
                // IDOR guard: never hand somebody else's order (and address) to this caller.
                return string.Equals(existing.BuyerEmail, email, StringComparison.OrdinalIgnoreCase)
                    ? await LoadAsync(existing.Id, ct)
                    : OrderErrors.PaymentIntentInUse;
            }
        }

        var priced = await pricing.PriceAsync(basket, command.DeliveryMethodId, ct);
        if (priced.IsFailure) return Result<OrderDto>.Fail(priced.Errors);
        var price = priced.Value;

        var order = new Order(
            buyerEmail: email,
            items: price.Lines.Select(l => new OrderItem
            {
                ItemOrdered = new ProductItemOrdered { ProductId = l.ProductId, ProductName = l.Name, PictureUrl = l.PictureUrl },
                Price = l.UnitPrice,
                Quantity = l.Quantity,
            }).ToList(),
            deliveryMethodId: price.DeliveryMethodId,
            shippingPrice: price.Shipping,
            shipToAddress: new OrderAddress
            {
                FirstName = command.ShipToAddress.FirstName,
                LastName = command.ShipToAddress.LastName,
                Street = command.ShipToAddress.Street,
                City = command.ShipToAddress.City,
                Country = command.ShipToAddress.Country,
            },
            subTotal: price.SubTotal,
            discount: price.Discount,
            couponCode: price.CouponCode,
            paymentMethod: command.PaymentMethod,
            paymentIntentId: command.PaymentMethod == PaymentMethod.Card ? basket.PaymentIntentId : null);

        var saved = await unitOfWork.ExecuteInTransactionAsync(async tct =>
        {
            var reserved = await stock.ReserveAsync(price.Lines, order.Id, tct);
            if (reserved.IsFailure) return Result<Guid>.Fail(reserved.Errors); // → rollback

            if (price.CouponCode is not null && !await coupons.TryUseAsync(price.CouponCode, tct))
                return Result<Guid>.Fail(OrderErrors.InvalidCoupon(price.CouponCode)); // → rollback

            unitOfWork.Repository<Order, Guid>().Add(order);
            await unitOfWork.SaveChangesAsync(tct);
            return Result<Guid>.Ok(order.Id);
        }, ct);

        if (saved.IsFailure) return Result<OrderDto>.Fail(saved.Errors);

        // ----- after commit: fast, non-critical work -----
        // The order is committed: a Redis / job-queue hiccup must not turn it into a 500
        // (the client would retry and could place the same cash order twice).
        try
        {
            await baskets.DeleteAsync(command.BasketId, CancellationToken.None);
            jobs.Enqueue<IOrderNotificationJob>(job => job.SendOrderConfirmationAsync(order.Id));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Post-checkout work failed for order {OrderId}", order.Id);
        }

        ApplicationDiagnostics.OrdersCreated.Add(1);
        ApplicationDiagnostics.Revenue.Add((double)order.Total);

        return await LoadAsync(order.Id, ct);
    }

    private async Task<Result<OrderDto>> LoadAsync(Guid id, CancellationToken ct)
    {
        var dto = await orders.FirstOrDefaultAsync(new OrderByIdSpecification(id, null), OrderProjections.ToDto, ct);
        return dto is null ? OrderErrors.NotFound(id) : dto.WithAbsoluteUrls(urls);
    }
}
