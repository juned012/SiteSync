using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Projects;
using SiteSync.API.Models;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequireFeature("projects")]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projectService;
    private readonly ICurrentUserService _currentUser;

    public ProjectsController(IProjectService projectService, ICurrentUserService currentUser)
    {
        _projectService = projectService; _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ProjectFilterDto filter)
    {
        var (items, total) = await _projectService.GetAllAsync(filter, _currentUser);
        return Ok(PagedResponse<ProjectResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("next-code")]
    public async Task<IActionResult> GetNextCode()
    {
        var code = await _projectService.GetNextProjectCodeAsync(_currentUser);
        return Ok(ApiResponse<string>.Ok(code, "Next project code generated"));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var project = await _projectService.GetByIdAsync(id, _currentUser);
        return Ok(ApiResponse<ProjectResponseDto>.Ok(project));
    }

    [HttpPost]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> Create([FromBody] CreateProjectDto dto)
    {
        var project = await _projectService.CreateAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<ProjectResponseDto>.Ok(project, "Project created"));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProjectDto dto)
    {
        await _projectService.UpdateAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Project updated"));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.AdminOrAbove)]
    public async Task<IActionResult> Delete(int id)
    {
        await _projectService.DeleteAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Project deleted"));
    }

    [HttpGet("{id:int}/team")]
    public async Task<IActionResult> GetTeam(int id)
    {
        var assignments = await _projectService.GetTeamAsync(id);
        return Ok(ApiResponse<IEnumerable<ProjectAssignment>>.Ok(assignments));
    }

    [HttpPost("{id:int}/team")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> AssignUser(int id, [FromBody] AssignUserToProjectDto dto)
    {
        await _projectService.AssignUserAsync(id, dto.UserId, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "User assigned to project"));
    }

    [HttpDelete("{id:int}/team/{userId:int}")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> UnassignUser(int id, int userId)
    {
        await _projectService.UnassignUserAsync(id, userId, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "User removed from project"));
    }
}
