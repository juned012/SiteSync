using SiteSync.API.Common;
using SiteSync.API.DTOs.Tasks;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class TaskMapper
{
    public static TaskResponseDto ToResponse(TaskItem t) => new()
    {
        Id = t.Id,
        OrgId = t.OrgId,
        ProjectId = t.ProjectId,
        ProjectName = t.ProjectName,
        Title = t.Title,
        Description = t.Description,
        AssignedTo = t.AssignedTo,
        AssignedToName = t.AssignedToName,
        AssignedBy = t.AssignedBy,
        AssignedByName = t.AssignedByName,
        Priority = t.Priority,
        Status = t.Status,
        Progress = t.Progress,
        StartDate = t.StartDate,
        DueDate = t.DueDate,
        CompletionDate = t.CompletionDate,
        CreatedAt = t.CreatedAt,
        UpdatedAt = t.UpdatedAt
    };

    public static TaskItem ToEntity(CreateTaskDto dto, int orgId, int assignedBy) => new()
    {
        OrgId = orgId,
        ProjectId = dto.ProjectId,
        Title = dto.Title,
        Description = dto.Description,
        AssignedTo = dto.AssignedTo,
        AssignedBy = assignedBy,
        Priority = dto.Priority,
        Status = AppConstants.TaskStatus.Todo,
        StartDate = dto.StartDate,
        DueDate = dto.DueDate
    };

    public static TaskCommentResponseDto ToCommentResponse(TaskComment c) => new()
    {
        Id = c.Id,
        TaskId = c.TaskId,
        UserId = c.UserId,
        UserName = c.UserName,
        Comment = c.Comment,
        CreatedAt = c.CreatedAt
    };
}
