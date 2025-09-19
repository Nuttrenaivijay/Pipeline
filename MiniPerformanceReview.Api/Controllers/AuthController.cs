using Microsoft.AspNetCore.Mvc;
using MiniPerformanceReview.Api.DTOs;
using MiniPerformanceReview.Api.Services;

namespace MiniPerformanceReview.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IOtpService _otp;

    public AuthController(IAuthService auth, IOtpService otp)
    {
        _auth = auth; _otp = otp;
    }

    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register([FromBody] RegisterRequest req)
    {
        try
        {
            var res = await _auth.RegisterAsync(req);
            return Ok(ApiResponse<AuthResponse>.Ok(res, "Registered"));
        }
        catch (Exception ex) { return BadRequest(ApiResponse<AuthResponse>.Fail(ex.Message)); }
    }

    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login([FromBody] LoginRequest req)
    {
        try
        {
            var res = await _auth.LoginAsync(req);
            return Ok(ApiResponse<AuthResponse>.Ok(res, "Logged in"));
        }
        catch (Exception ex) { return Unauthorized(ApiResponse<AuthResponse>.Fail(ex.Message)); }
    }

    [HttpPost("request-password-reset")]
    public async Task<ActionResult<ApiResponse<string>>> RequestPasswordReset([FromBody] RequestPasswordResetDto req)
    {
        await _otp.GenerateAndSendAsync(req.Email);
        return Ok(ApiResponse<string>.Ok("If the email exists, an OTP has been sent."));
    }

    [HttpPost("verify-otp-reset")]
    public async Task<ActionResult<ApiResponse<string>>> VerifyOtpReset([FromBody] VerifyOtpResetDto req)
    {
        var ok = await _otp.VerifyAndResetPasswordAsync(req.Email, req.Otp, req.NewPassword);
        if (!ok) return BadRequest(ApiResponse<string>.Fail("Invalid or expired OTP"));
        return Ok(ApiResponse<string>.Ok("Password reset successful"));
    }
}
