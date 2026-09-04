using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteSync.API.Auth;
using SiteSync.API.Authorization;
using SiteSync.API.Common;
using SiteSync.API.DTOs.Tasks;
using SiteSync.API.Services;

namespace SiteSync.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequireFeature("tasks")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;
    private readonly ICurrentUserService _currentUser;

    public TasksController(ITaskService taskService, ICurrentUserService currentUser)
    {
        _taskService = taskService; _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] TaskFilterDto filter)
    {
        var (items, total) = await _taskService.GetAllAsync(filter, _currentUser);
        return Ok(PagedResponse<TaskResponseDto>.Create(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var task = await _taskService.GetByIdAsync(id, _currentUser);
        return Ok(ApiResponse<TaskResponseDto>.Ok(task));
    }

    [HttpPost]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> Create([FromBody] CreateTaskDto dto)
    {
        var task = await _taskService.CreateAsync(dto, _currentUser);
        return StatusCode(201, ApiResponse<TaskResponseDto>.Ok(task, "Task created"));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.SupervisorOrAbove)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTaskDto dto)
    {
        await _taskService.UpdateAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Task updated"));
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateTaskStatusDto dto)
    {
        await _taskService.UpdateStatusAsync(id, dto, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Task status updated"));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.ManagerOrAbove)]
    public async Task<IActionResult> Delete(int id)
    {
        await _taskService.DeleteAsync(id, _currentUser);
        return Ok(ApiResponse<string>.Ok("", "Task deleted"));
    }

    [HttpGet("{id:int}/comments")]
    public async Task<IActionResult> GetComments(int id)
    {
        var comments = await _taskService.GetCommentsAsync(id);
        return Ok(ApiResponse<IEnumerable<TaskCommentResponseDto>>.Ok(comments));
    }

    [HttpPost("{id:int}/comments")]
    public async Task<IActionResult> AddComment(int id, [FromBody] AddTaskCommentDto dto)
    {
        var comment = await _taskService.AddCommentAsync(id, dto.Comment, _currentUser);
        return StatusCode(201, ApiResponse<TaskCommentResponseDto>.Ok(comment, "Comment added"));
    }
}
