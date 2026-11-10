using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Products.Specifications;
using E_Commerce.Application.Features.Suppliers;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Products;
using E_Commerce.Domain.Entities.Purchasing;

namespace E_Commerce.Application.Features.PurchaseOrders.Commands.CreatePurchaseOrder;

internal sealed class CreatePurchaseOrderCommandHandler(
    IUnitOfWork unitOfWork,
    IReadRepository<Supplier> suppliers,
    IReadRepository<Product> products,
    IReadRepository<PurchaseOrder> purchaseOrders)
    : ICommandHandler<CreatePurchaseOrderCommand, PurchaseOrderDto>
{
    public async Task<Result<PurchaseOrderDto>> Handle(CreatePurchaseOrderCommand command, CancellationToken ct)
    {
        var ids = command.Items.Select(i => i.ProductId).Distinct().ToList();

        var supplierTask = suppliers.AnyAsync(s => s.Id == command.SupplierId && s.IsActive, ct);
        var productsTask = products.ListAsync(new ProductsByIdsSpecification(ids), p => new { p.Id, p.Name }, ct);
        await Task.WhenAll(supplierTask, productsTask);

        if (!supplierTask.Result) return SupplierErrors.NotFound(command.SupplierId);

        var names = productsTask.Result.ToDictionary(p => p.Id, p => p.Name);
        var missing = ids.Where(id => !names.ContainsKey(id)).ToList();
        if (missing.Count > 0)
            return Error.NotFound("Product.NotFound", $"Unknown product ids: {string.Join(", ", missing)}.");

        var purchaseOrder = new PurchaseOrder
        {
            SupplierId = command.SupplierId,
            ExpectedDeliveryDate = command.ExpectedDeliveryDate,
            Notes = command.Notes,
            Items = command.Items.Select(i => new PurchaseOrderItem
            {
                ProductId = i.ProductId,
                ProductName = names[i.ProductId],
                Quantity = i.Quantity,
                UnitCost = i.UnitCost,
            }).ToList(),
        };

        unitOfWork.Repository<PurchaseOrder, int>().Add(purchaseOrder);
        await unitOfWork.SaveChangesAsync(ct);

        var dto = await purchaseOrders.FirstOrDefaultAsync(
            new PurchaseOrderByIdSpecification(purchaseOrder.Id), PurchaseOrderProjections.ToDto, ct);
        return dto!;
    }
}
