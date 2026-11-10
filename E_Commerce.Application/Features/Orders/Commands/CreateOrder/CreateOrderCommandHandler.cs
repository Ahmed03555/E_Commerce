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
    ICurrentUser currentUser,
    IImageUrlBuilder urls)
    : ICommandHandler<CreateOrderCommand, OrderDto>
{
    public async Task<Result<OrderDto>> Handle(CreateOrderCommand command, CancellationToken ct)
    {
        if (currentUser.Email is not { } email) return Error.Unauthorized();

        var basket = await baskets.GetAsync(command.BasketId, ct);
        if (basket is null) return BasketErrors.NotFound(command.BasketId);

        if (command.PaymentMethod == PaymentMethod.Card)
        {
            if (string.IsNullOrEmpty(basket.PaymentIntentId)) return OrderErrors.PaymentIntentRequired;

            // Idempotency: the client retried checkout → return the order that already exists.
            var existingId = await orders.FirstOrDefaultAsync(
                new OrderByPaymentIntentSpecification(basket.PaymentIntentId), o => (Guid?)o.Id, ct);
            if (existingId is { } id) return await LoadAsync(id, ct);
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

            if (price.CouponCode is not null)
            {
                var coupon = await unitOfWork.Repository<Coupon, int>()
                    .FirstOrDefaultAsync(new CouponByCodeSpecification(price.CouponCode, tracking: true), tct);
                coupon?.MarkUsed();
            }

            unitOfWork.Repository<Order, Guid>().Add(order);
            await unitOfWork.SaveChangesAsync(tct);
            return Result<Guid>.Ok(order.Id);
        }, ct);

        if (saved.IsFailure) return Result<OrderDto>.Fail(saved.Errors);

        // ----- after commit: fast, non-critical work -----
        await baskets.DeleteAsync(command.BasketId, ct);
        jobs.Enqueue<IOrderNotificationJob>(job => job.SendOrderConfirmationAsync(order.Id));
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
