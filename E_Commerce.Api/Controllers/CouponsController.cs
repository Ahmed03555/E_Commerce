using E_Commerce.Application.Features.Coupons;
using E_Commerce.Application.Features.Coupons.Queries.ValidateCoupon;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce.Api.Controllers;

[Route("api/coupons")]
public sealed class CouponsController : ApiController
{
    /// <summary>Preview a coupon on the cart page: GET /api/coupons/validate?code=WELCOME10&amp;subTotal=120</summary>
    [HttpGet("validate")]
    public async Task<ActionResult<CouponValidationDto>> Validate([FromQuery] ValidateCouponQuery query, CancellationToken ct) =>
        FromResult(await Sender.Send(query, ct));
}
