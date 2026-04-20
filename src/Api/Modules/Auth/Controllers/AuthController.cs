using System.Net;
using AuthService.Api.Common.Responses;
using AuthService.Api.Modules.Auth.DTOs;
using AuthService.Api.Modules.Auth.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserDto = AuthService.Api.Modules.Users.DTOs;

namespace AuthService.Api.Modules.Auth.Controllers;

[Route("api/auth")]
[ApiController]
public class AuthController : Controller
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register", Name = "Register")]
    [Tags("Auth")]
    public async Task<IActionResult> RegisterAsync([FromBody] RegisterRequestDto request)
    {
        var result = await _authService.RegisterAsync(request);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.Error, null, (int)HttpStatusCode.BadRequest));
        }

        return Ok(ApiResponse<UserDto.DetailResponseDto?>.Success(result.Value, "User registered successfully", (int)HttpStatusCode.OK));
    }

    [HttpPost("verify-email", Name = "Verify Email")]
    [Tags("Auth")]
    public async Task<IActionResult> VerifyEmailAsync([FromBody] VerifyEmailRequestDto request)
    {
        var result = await _authService.VerifyEmailAsync(request.Token);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.Error, null, (int)HttpStatusCode.BadRequest));
        }

        return Ok(ApiResponse<UserDto.DetailResponseDto?>.Success(result.Value, "Email verified successfully", (int)HttpStatusCode.OK));
    }

    [HttpPost("login", Name = "Login")]
    [Tags("Auth")]
    public async Task<IActionResult> LoginAsync([FromBody] LoginRequestDto request)
    {
        var result = await _authService.LoginAsync(request);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.Error, null, (int)HttpStatusCode.BadRequest));
        }

        return Ok(ApiResponse<LoginResponseDto?>.Success(result.Value, "Logged in successfully", (int)HttpStatusCode.OK));
    }

    [HttpGet("me", Name = "Get Me")]
    [Tags("Auth")]
    [Authorize]
    public async Task<IActionResult> GetMeAsync()
    {
        var authHeader = HttpContext.Request.Headers["Authorization"].FirstOrDefault();
        if (authHeader == null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Token is missing", null, (int)HttpStatusCode.Unauthorized));
        }

        var token = authHeader.Substring("Bearer ".Length).Trim();

        var result = await _authService.GetMeAsync(token);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.Error, null, (int)HttpStatusCode.BadRequest));
        }

        return Ok(ApiResponse<UserDto.DetailResponseDto?>.Success(result.Value, "User retrieved successfully", (int)HttpStatusCode.OK));
    }

    [HttpPost("refresh-token", Name = "Refresh Token")]
    [Tags("Auth")]
    public async Task<IActionResult> RefreshTokenAsync([FromBody] RefreshTokenRequestDto request)
    {
        var result = await _authService.RefreshTokenAsync(request);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.Error, null, (int)HttpStatusCode.BadRequest));
        }

        return Ok(ApiResponse<LoginResponseDto?>.Success(result.Value, "Token refreshed successfully", (int)HttpStatusCode.OK));
    }

    [HttpPost("password-recovery", Name = "Password Recovery")]
    [Tags("Auth")]
    public async Task<IActionResult> PasswordRecoveryAsync([FromBody] PasswordRecoveryRequestDto request)
    {
        var result = await _authService.PasswordRecoveryAsync(request);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.Error, null, (int)HttpStatusCode.BadRequest));
        }

        return Ok(ApiResponse<object?>.Success(null, "Password recovery email sent successfully", (int)HttpStatusCode.OK));
    }

    [HttpPost("reset-password", Name = "Reset Password")]
    [Tags("Auth")]
    public async Task<IActionResult> ResetPasswordAsync([FromBody] ResetPasswordRequestDto request)
    {
        var result = await _authService.ResetPasswordAsync(request);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object>.Fail(result.Error, null, (int)HttpStatusCode.BadRequest));
        }

        return Ok(ApiResponse<UserDto.DetailResponseDto?>.Success(result.Value, "Password reset successfully", (int)HttpStatusCode.OK));
    }

    [HttpPost("logout", Name = "Logout")]
    [Tags("Auth")]
    [Authorize]
    public async Task<IActionResult> LogoutAsync()
    {
        var authHeader = HttpContext.Request.Headers["Authorization"].FirstOrDefault();
        if (authHeader == null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Token is missing", null, (int)HttpStatusCode.Unauthorized));
        }

        var token = authHeader.Substring("Bearer ".Length).Trim();

        var result = await _authService.LogoutAsync(token);
        if (!result.IsSuccess)
        {
            return BadRequest(ApiResponse<object?>.Fail(result.Error, null, (int)HttpStatusCode.BadRequest));
        }

        return Ok(ApiResponse<object?>.Success(null, "Logged out successfully", (int)HttpStatusCode.OK));
    }
}