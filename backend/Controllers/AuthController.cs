using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Auth;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    /// <summary>Common login for all roles</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
    {
        var result = await _auth.LoginAsync(dto);
        return Ok(ApiResponse<LoginResponseDto>.Ok(result, "Login successful"));
    }

    /// <summary>Register as a new Contractor (creates Org + Admin user + Trial subscription)</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterContractorDto dto)
    {
        var result = await _auth.RegisterContractorAsync(dto);
        return StatusCode(201, ApiResponse<LoginResponseDto>.Ok(result, "Registration successful"));
    }

    /// <summary>Change your own password</summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var userId = int.Parse(User.FindFirst(AppConstants.Claims.UserId)!.Value);
        await _auth.ChangePasswordAsync(userId, dto);
        return Ok(ApiResponse<string>.Ok("", "Password changed successfully"));
    }

    /// <summary>Logout session and record audit event</summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var userIdClaim = User.FindFirst(AppConstants.Claims.UserId)?.Value;
        var orgIdClaim = User.FindFirst(AppConstants.Claims.OrgId)?.Value;

        if (int.TryParse(userIdClaim, out var userId))
        {
            int? orgId = int.TryParse(orgIdClaim, out var oId) ? oId : null;
            await _auth.LogoutAsync(userId, orgId);
        }

        return Ok(ApiResponse<string>.Ok("", "Logged out successfully"));
    }
}