using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Users;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUser;
    private readonly IJwtTokenService _jwt;

    public UsersController(
        IUserService userService,
        IAuthService authService,
        ICurrentUserService currentUser,
        IJwtTokenService jwt)
    {
        _userService = userService;
        _authService = authService;
        _currentUser = currentUser;
        _jwt = jwt;
    }

    /// <summary>Get paginated list of users (org-scoped)</summary>
    [HttpGet]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> GetAll([FromQuery] UserFilterDto filter)
    {
        var (items, total) = await _userService.GetUsersAsync(filter, _currentUser);
        return Ok(PagedResponse<UserResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    /// <summary>Get my own profile</summary>
    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile()
    {
        var user = await _userService.GetByIdAsync(_currentUser.UserId, _currentUser);
        return Ok(ApiResponse<UserResponseDto>.Ok(user));
    }

    /// <summary>Get user by ID</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var user = await _userService.GetByIdAsync(id, _currentUser);
        return Ok(ApiResponse<UserResponseDto>.Ok(user));
    }

    /// <summary>Create a new user (Manager, Supervisor, Labour)</summary>
    [HttpPost]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
    {
        var user = await _userService.CreateUserAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<UserResponseDto>.Ok(user, "User created successfully"));
    }

    /// <summary>Update my own profile (accessible to all roles: Labour, Supervisor, Manager, Admin, SuperAdmin)</summary>
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateUserDto dto)
    {
        await _userService.UpdateUserAsync(_currentUser.UserId, dto, _currentUser);
        var updatedUser = await _userService.GetByIdAsync(_currentUser.UserId, _currentUser);
        var newToken = _jwt.GenerateToken(updatedUser.Id, updatedUser.OrgId, updatedUser.Username, updatedUser.Role, updatedUser.FullName);
        return Ok(ApiResponse<UserProfileUpdateResponseDto>.Ok(
            new UserProfileUpdateResponseDto { Token = newToken, User = updatedUser },
            "Profile updated successfully"));
    }

    /// <summary>Update user profile (Self or Manager/Admin for others)</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUserDto dto)
    {
        await _userService.UpdateUserAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "User updated successfully"));
    }

    /// <summary>Activate or deactivate a user</summary>
    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> ToggleStatus(int id, [FromQuery] bool isActive)
    {
        await _userService.ActivateDeactivateAsync(id, isActive, _currentUser);
        return Ok(ApiResponse<string>.Ok("", isActive ? "User activated" : "User deactivated"));
    }

    /// <summary>Admin/Manager resets another user's password</summary>
    [HttpPost("{id:int}/reset-password")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] AdminResetPasswordDto dto)
    {
        await _authService.AdminResetPasswordAsync(_currentUser.UserId, id, dto.NewPassword, dto.ForceChangeOnLogin);
        return Ok(ApiResponse<string>.Ok("", "Password reset successfully"));
    }

    /// <summary>Delete a user</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> Delete(int id)
    {
        await _userService.DeleteUserAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "User deleted successfully"));
    }
}
