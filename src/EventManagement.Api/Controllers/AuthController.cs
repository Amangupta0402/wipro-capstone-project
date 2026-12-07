using EventManagement.Application.Interfaces;
using EventManagement.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[Route("api/auth")]
public class AuthController(IIdentityService identity, IWebHostEnvironment env) : ApiControllerBase
{
    [HttpPost("register"), AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct) =>
        Ok(await identity.RegisterAsync(request, ct));

    [HttpPost("login"), AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct) =>
        Ok(await identity.LoginAsync(request, ct));

    [HttpPost("forgot-password"), AllowAnonymous]
    public async Task<ActionResult<MessageResponse>> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        var token = await identity.ForgotPasswordAsync(request.Email, ct);
        // Same answer whether or not the account exists (prevents user enumeration).
        return Ok(new MessageResponse("If an account exists for that e-mail, a reset link has been sent.",
            env.IsDevelopment() ? token : null));
    }

    [HttpPost("reset-password"), AllowAnonymous]
    public async Task<ActionResult<MessageResponse>> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        await identity.ResetPasswordAsync(request, ct);
        return Ok(new MessageResponse("Your password has been reset. You can now sign in."));
    }

    [HttpGet("me"), Authorize]
    public async Task<ActionResult<UserDto>> GetProfile(CancellationToken ct) =>
        Ok(await identity.GetUserAsync(Me.Id, ct));

    [HttpPut("me"), Authorize]
    public async Task<ActionResult<UserDto>> UpdateProfile(UpdateProfileRequest request, CancellationToken ct) =>
        Ok(await identity.UpdateProfileAsync(Me.Id, request, ct));
}
