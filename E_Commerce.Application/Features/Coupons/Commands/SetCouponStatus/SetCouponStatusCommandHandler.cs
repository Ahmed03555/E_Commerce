using E_Commerce.Application.Abstractions.Messaging;
using E_Commerce.Application.Features.Coupons.Specifications;
using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities.Marketing;

namespace E_Commerce.Application.Features.Coupons.Commands.SetCouponStatus;

internal sealed class SetCouponStatusCommandHandler(IUnitOfWork unitOfWork) : ICommandHandler<SetCouponStatusCommand>
{
    public async Task<Result> Handle(SetCouponStatusCommand command, CancellationToken ct)
    {
        var coupon = await unitOfWork.Repository<Coupon, int>()
            .FirstOrDefaultAsync(new CouponByIdSpecification(command.Id, tracking: true), ct);
        if (coupon is null) return Error.NotFound("Coupon.NotFound", $"Coupon {command.Id} was not found.");

        coupon.IsActive = command.IsActive;
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Ok();
    }
}
