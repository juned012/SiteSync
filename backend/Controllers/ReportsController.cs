using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Reports;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ICurrentUserService _currentUser;

    public ReportsController(IReportService reportService, ICurrentUserService currentUser)
    {
        _reportService = reportService;
        _currentUser = currentUser;
    }

    // ── DAILY PROGRESS REPORTS ────────────────────────────────

    [HttpGet("daily")]
    [RequireFeature("reports")]
    public async Task<IActionResult> GetDailyReports([FromQuery] DailyReportFilterDto filter)
    {
        var (items, total) = await _reportService.GetDailyReportsAsync(filter, _currentUser);
        return Ok(PagedResponse<DailyReportResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("daily/{id:int}")]
    [RequireFeature("reports")]
    public async Task<IActionResult> GetDailyReportById(int id)
    {
        var report = await _reportService.GetDailyReportByIdAsync(id, _currentUser);
        return Ok(ApiResponse<DailyReportResponseDto>.Ok(report));
    }

    [HttpPost("daily")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    [RequireFeature("reports")]
    public async Task<IActionResult> CreateDailyReport([FromBody] CreateDailyReportDto dto)
    {
        var report = await _reportService.CreateDailyReportAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<DailyReportResponseDto>.Ok(report, "Report submitted"));
    }

    [HttpPut("daily/{id:int}")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    [RequireFeature("reports")]
    public async Task<IActionResult> UpdateDailyReport(int id, [FromBody] UpdateDailyReportDto dto)
    {
        var report = await _reportService.UpdateDailyReportAsync(id, dto, _currentUser);
        return Ok(ApiResponse<DailyReportResponseDto>.Ok(report, "Report updated"));
    }

    [HttpDelete("daily/{id:int}")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    [RequireFeature("reports")]
    public async Task<IActionResult> DeleteDailyReport(int id)
    {
        await _reportService.DeleteDailyReportAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Report deleted"));
    }

    // ── ANALYTICAL SUMMARY REPORTS ────────────────────────────

    [HttpGet("summary")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    [RequireFeature("analytics")]
    public async Task<IActionResult> GetSummary([FromQuery] ReportSummaryFilterDto filter)
    {
        var summary = await _reportService.GetSummaryAsync(filter, _currentUser);
        return Ok(ApiResponse<ReportSummaryResponseDto>.Ok(summary));
    }
}
