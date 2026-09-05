using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.AuditLogs;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = Policies.ManagerOrAbove)]
[RequireFeature("audit")]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;
    private readonly ICurrentUserService _currentUser;

    public AuditLogsController(IAuditLogService auditLogService, ICurrentUserService currentUser)
    {
        _auditLogService = auditLogService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] AuditLogFilterDto filter)
    {
        var (items, total) = await _auditLogService.GetAllAsync(filter, _currentUser);
        return Ok(PagedResponse<AuditLogResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("analytics")]
    public async Task<IActionResult> GetAnalytics([FromQuery] int? orgId)
    {
        var analytics = await _auditLogService.GetAnalyticsAsync(orgId, _currentUser);
        return Ok(ApiResponse<AuditLogAnalyticsDto>.Ok(analytics, "Audit analytics retrieved successfully"));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var log = await _auditLogService.GetByIdAsync(id, _currentUser);
        return Ok(ApiResponse<AuditLogResponseDto>.Ok(log, "Audit log retrieved successfully"));
    }
}
