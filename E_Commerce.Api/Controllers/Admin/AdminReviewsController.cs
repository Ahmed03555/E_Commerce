using E_Commerce.Application.Common;
using E_Commerce.Application.Features.Products.Commands.DeleteReview;
using E_Commerce.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers.Admin;

[Authorize(Policy = Policies.AdminOnly)]
[Route("api/admin/reviews")]
public sealed class AdminReviewsController : ApiController
{
    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id, CancellationToken ct) =>
        FromResult(await Sender.Send(new DeleteReviewCommand(id), ct));
}
