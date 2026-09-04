using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Reports;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequireFeature("reports")]
public class DailyReportsController : ControllerBase
{
    private readonly IDailyReportService _reportService;
    private readonly ICurrentUserService _currentUser;

    public DailyReportsController(IDailyReportService reportService, ICurrentUserService currentUser)
    {
        _reportService = reportService; _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] DailyReportFilterDto filter)
    {
        var (items, total) = await _reportService.GetAllAsync(filter, _currentUser);
        return Ok(PagedResponse<DailyReportResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var report = await _reportService.GetByIdAsync(id);
        return Ok(ApiResponse<DailyReportResponseDto>.Ok(report));
    }

    [HttpPost]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> Create([FromBody] CreateDailyReportDto dto)
    {
        var report = await _reportService.CreateAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<DailyReportResponseDto>.Ok(report, "Report submitted"));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateDailyReportDto dto)
    {
        await _reportService.UpdateAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Report updated"));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> Delete(int id)
    {
        await _reportService.DeleteAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Report deleted"));
    }
}
