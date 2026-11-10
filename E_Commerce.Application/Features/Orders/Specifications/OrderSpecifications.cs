using E_Commerce.Domain.Entities.Orders;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Application.Features.Orders.Specifications;

/// <summary>Order by id; when <paramref name="buyerEmail"/> is given the order must belong to that buyer.</summary>
internal sealed class OrderByIdSpecification : Specification<Order>
{
    public OrderByIdSpecification(Guid id, string? buyerEmail, bool tracking = false, bool includeItems = false)
        : base(o => o.Id == id)
    {
        if (buyerEmail is not null) And(o => o.BuyerEmail == buyerEmail);
        if (includeItems) AddInclude(o => o.Items);
        if (tracking) EnableTracking();
    }
}

internal sealed class OrderByPaymentIntentSpecification : Specification<Order>
{
    public OrderByPaymentIntentSpecification(string paymentIntentId, bool tracking = false, bool includeItems = false)
        : base(o => o.PaymentIntentId == paymentIntentId)
    {
        if (includeItems) AddInclude(o => o.Items);
        if (tracking) EnableTracking();
    }
}

/// <summary>Orders list filter (customer: own orders; admin: everything). Uses IX_Orders_BuyerEmail_OrderDate.</summary>
internal sealed class OrdersFilterSpecification : Specification<Order>
{
    public OrdersFilterSpecification(string? buyerEmail, OrderStatus? status, DateTimeOffset? from, DateTimeOffset? to)
    {
        if (!string.IsNullOrWhiteSpace(buyerEmail)) And(o => o.BuyerEmail == buyerEmail);
        if (status is { } s) And(o => o.Status == s);
        if (from is { } f) And(o => o.OrderDate >= f);
        if (to is { } t) And(o => o.OrderDate <= t);
    }

    public OrdersFilterSpecification(
        string? buyerEmail, OrderStatus? status, DateTimeOffset? from, DateTimeOffset? to, int pageIndex, int pageSize)
        : this(buyerEmail, status, from, to)
    {
        AddOrderByDescending(o => o.OrderDate);
        ApplyPaging(pageIndex, pageSize);
    }
}

internal sealed class DeliveryMethodByIdSpecification(int id)
    : Specification<DeliveryMethod>(d => d.Id == id);
