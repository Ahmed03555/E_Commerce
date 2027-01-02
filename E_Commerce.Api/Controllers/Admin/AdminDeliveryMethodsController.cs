using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Orders;
using E_Commerce.Application.Features.Orders.Commands.DeleteDeliveryMethod;
using E_Commerce.Application.Features.Orders.Commands.SaveDeliveryMethod;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers.Admin;

[Authorize(Policy = Policies.AdminOnly)]
[Route("api/admin/delivery-methods")]
public sealed class AdminDeliveryMethodsController : ApiController
{
    [HttpPost]
    public async Task<ActionResult<DeliveryMethodDto>> Create(DeliveryMethodInput input, CancellationToken ct) =>
        FromResult(await Sender.Send(new SaveDeliveryMethodCommand(input), ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<DeliveryMethodDto>> Update(int id, DeliveryMethodInput input, CancellationToken ct) =>
        FromResult(await Sender.Send(new SaveDeliveryMethodCommand(input, id), ct));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id, CancellationToken ct) =>
        FromResult(await Sender.Send(new DeleteDeliveryMethodCommand(id), ct));
}
