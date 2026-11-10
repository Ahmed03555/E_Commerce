using System.Text.Json.Serialization;
using E_Commerce.Application.Abstractions.Messaging;

namespace E_Commerce.Application.Features.Coupons.Commands.SetCouponStatus;

/// <summary>Admin: activate / deactivate a coupon.</summary>
public sealed record SetCouponStatusCommand : ICommand
{
    [JsonIgnore] public int Id { get; init; }
    public bool IsActive { get; init; }
}
