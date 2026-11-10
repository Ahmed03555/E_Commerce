using E_Commerce.Domain.Common;
using E_Commerce.Domain.Entities.Purchasing;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Application.Features.PurchaseOrders;

internal sealed class PurchaseOrderByIdSpecification : Specification<PurchaseOrder>
{
    public PurchaseOrderByIdSpecification(int id, bool tracking = false, bool includeItems = false) : base(po => po.Id == id)
    {
        if (includeItems) AddInclude(po => po.Items);
        if (tracking) EnableTracking();
    }
}

internal sealed class PurchaseOrdersFilterSpecification : Specification<PurchaseOrder>
{
    public PurchaseOrdersFilterSpecification(int? supplierId, PurchaseOrderStatus? status)
    {
        if (supplierId is { } s) And(po => po.SupplierId == s);
        if (status is { } st) And(po => po.Status == st);
    }

    public PurchaseOrdersFilterSpecification(int? supplierId, PurchaseOrderStatus? status, int pageIndex, int pageSize)
        : this(supplierId, status)
    {
        AddOrderByDescending(po => po.Id);
        ApplyPaging(pageIndex, pageSize);
    }
}

internal static class PurchaseOrderErrors
{
    public static Error NotFound(int id) => Error.NotFound("PurchaseOrder.NotFound", $"Purchase order {id} was not found.");
}
