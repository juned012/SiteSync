using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Attendance;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequireFeature("attendance")]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;
    private readonly ICurrentUserService _currentUser;

    public AttendanceController(IAttendanceService attendanceService, ICurrentUserService currentUser)
    {
        _attendanceService = attendanceService; _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] AttendanceFilterDto filter)
    {
        var (items, total) = await _attendanceService.GetAllAsync(filter, _currentUser);
        return Ok(PagedResponse<AttendanceResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpPost]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> MarkAttendance([FromBody] MarkAttendanceDto dto)
    {
        await _attendanceService.MarkAsync(dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Attendance marked"));
    }

    [HttpPost("bulk")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> BulkMark([FromBody] BulkAttendanceDto dto)
    {
        var count = await _attendanceService.BulkMarkAsync(dto, _currentUser);
        return Ok(ApiResponse<int>.Ok(count, $"Attendance marked for {count} users"));
    }

    [HttpGet("my-summary")]
    public async Task<IActionResult> GetMySummary()
    {
        var summary = await _attendanceService.GetMySummaryAsync(_currentUser);
        return Ok(ApiResponse<AttendanceSummaryDto>.Ok(summary));
    }

    [HttpGet("summary/{userId:int}")]
    public async Task<IActionResult> GetSummary(int userId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
    {
        var summary = await _attendanceService.GetSummaryAsync(userId, startDate, endDate, _currentUser);
        return Ok(ApiResponse<AttendanceSummaryDto>.Ok(summary));
    }
}
