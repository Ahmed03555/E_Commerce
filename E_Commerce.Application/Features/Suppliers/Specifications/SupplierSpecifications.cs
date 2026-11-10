using E_Commerce.Domain.Entities.Purchasing;
using E_Commerce.Domain.Specifications;

namespace E_Commerce.Application.Features.Suppliers.Specifications;

internal sealed class SupplierByIdSpecification : Specification<Supplier>
{
    public SupplierByIdSpecification(int id, bool tracking = false) : base(s => s.Id == id)
    {
        if (tracking) EnableTracking();
    }
}

internal sealed class SuppliersFilterSpecification : Specification<Supplier>
{
    public SuppliersFilterSpecification(string? search)
    {
        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term))
            And(s => s.Name.Contains(term) || (s.Email != null && s.Email.Contains(term)));
    }

    public SuppliersFilterSpecification(string? search, int pageIndex, int pageSize) : this(search)
    {
        AddOrderBy(s => s.Name);
        ApplyPaging(pageIndex, pageSize);
    }
}
