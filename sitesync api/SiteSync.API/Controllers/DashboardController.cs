using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly ICurrentUserService _currentUser;

    public DashboardController(IDashboardService dashboardService, ICurrentUserService currentUser)
    {
        _dashboardService = dashboardService;
        _currentUser = currentUser;
    }

    /// <summary>Auto-detects user role and returns the appropriate dashboard data</summary>
    [HttpGet]
    public async Task<IActionResult> GetDashboard()
    {
        var dashboardData = await _dashboardService.GetDashboardAsync(_currentUser);
        return Ok(ApiResponse<object>.Ok(dashboardData));
    }
}
