using E_Commerce.Application.Features.Auth.Commands.ForgotPassword;
using E_Commerce.Application.Features.Auth.Commands.ResetPassword;
using E_Commerce.Application.Features.Auth.Commands.ChangePassword;
using E_Commerce.Application.Features.Auth.Commands.UpdateProfile;
using E_Commerce.Application.Features.Auth.Commands.LogoutAll;
using E_Commerce.Api.Extensions;
using E_Commerce.Application.Common.Dtos;
using E_Commerce.Application.Features.Auth;
using E_Commerce.Application.Features.Auth.Commands.Login;
using E_Commerce.Application.Features.Auth.Commands.Logout;
using E_Commerce.Application.Features.Auth.Commands.RefreshToken;
using E_Commerce.Application.Features.Auth.Commands.Register;
using E_Commerce.Application.Features.Auth.Commands.UpdateAddress;
using E_Commerce.Application.Features.Auth.Queries.CheckEmail;
using E_Commerce.Application.Features.Auth.Queries.GetAddress;
using E_Commerce.Application.Features.Auth.Queries.GetCurrentUser;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace E_Commerce.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController : ApiController
{
    [HttpPost("login")]
    [EnableRateLimiting(ApiServiceExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Login(LoginCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    [HttpPost("register")]
    [EnableRateLimiting(ApiServiceExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    [HttpPost("refresh")]
    [EnableRateLimiting(ApiServiceExtensions.AuthRateLimitPolicy)]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshTokenCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    [HttpPost("logout")]
    public async Task<ActionResult> Logout(LogoutCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    /// <summary>For a debounced "email already used?" check on the register form.</summary>
    [HttpGet("email-exists")]
    [EnableRateLimiting(ApiServiceExtensions.AuthRateLimitPolicy)] // stops e-mail enumeration
    [ResponseCache(Duration = 0, NoStore = true)]
    public async Task<ActionResult<bool>> EmailExists([FromQuery] string email, CancellationToken ct) =>
        FromResult(await Sender.Send(new CheckEmailQuery(email), ct));

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserDto>> Me(CancellationToken ct) =>
        FromResult(await Sender.Send(new GetCurrentUserQuery(), ct));

    [Authorize]
    [HttpGet("address")]
    public async Task<ActionResult<AddressDto>> GetAddress(CancellationToken ct) =>
        FromResult(await Sender.Send(new GetAddressQuery(), ct));

    [Authorize]
    [HttpPut("address")]
    public async Task<ActionResult<AddressDto>> UpdateAddress(AddressDto address, CancellationToken ct) =>
        FromResult(await Sender.Send(new UpdateAddressCommand(address), ct));

    [EnableRateLimiting(ApiServiceExtensions.AuthRateLimitPolicy)]
    [HttpPost("forgot-password")]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    [EnableRateLimiting(ApiServiceExtensions.AuthRateLimitPolicy)]
    [HttpPost("reset-password")]
    public async Task<ActionResult> ResetPassword(ResetPasswordCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    [Authorize]
    [EnableRateLimiting(ApiServiceExtensions.AuthRateLimitPolicy)]
    [HttpPost("change-password")]
    public async Task<ActionResult<AuthResponse>> ChangePassword(ChangePasswordCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    [Authorize]
    [HttpPut("profile")]
    public async Task<ActionResult> UpdateProfile(UpdateProfileCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));

    [Authorize]
    [HttpPost("logout-all")]
    public async Task<ActionResult> LogoutAll(CancellationToken ct) =>
        FromResult(await Sender.Send(new LogoutAllCommand(), ct));
}
