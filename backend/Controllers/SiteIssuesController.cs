using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Issues;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequireFeature("issues")]
public class SiteIssuesController : ControllerBase
{
    private readonly ISiteIssueService _issueService;
    private readonly ICurrentUserService _currentUser;

    public SiteIssuesController(ISiteIssueService issueService, ICurrentUserService currentUser)
    {
        _issueService = issueService; _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] IssueFilterDto filter)
    {
        var (items, total) = await _issueService.GetAllAsync(filter, _currentUser);
        return Ok(PagedResponse<IssueResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var issue = await _issueService.GetByIdAsync(id);
        return Ok(ApiResponse<IssueResponseDto>.Ok(issue));
    }

    [HttpPost]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> Create([FromBody] CreateIssueDto dto)
    {
        var issue = await _issueService.CreateAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<IssueResponseDto>.Ok(issue, "Issue reported"));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateIssueDto dto)
    {
        await _issueService.UpdateAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Issue updated"));
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateIssueStatusDto dto)
    {
        await _issueService.UpdateStatusAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Issue status updated"));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> Delete(int id)
    {
        await _issueService.DeleteAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Issue deleted"));
    }
}
