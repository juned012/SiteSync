using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Tasks;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface ITaskService
{
    Task<(IEnumerable<TaskResponseDto> Items, int Total)> GetAllAsync(TaskFilterDto filter, ICurrentUserService currentUser);
    Task<TaskResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser);
    Task<TaskResponseDto> CreateAsync(CreateTaskDto dto, ICurrentUserService currentUser);
    Task UpdateAsync(int id, UpdateTaskDto dto, ICurrentUserService currentUser);
    Task UpdateStatusAsync(int id, UpdateTaskStatusDto dto, ICurrentUserService currentUser);
    Task DeleteAsync(int id, ICurrentUserService currentUser);
    Task<IEnumerable<TaskCommentResponseDto>> GetCommentsAsync(int taskId);
    Task<TaskCommentResponseDto> AddCommentAsync(int taskId, string comment, ICurrentUserService currentUser);
}

public class TaskService : ITaskService
{
    private readonly ITaskRepository _tasks;
    private readonly IAuditLogRepository _audit;
    private readonly INotificationRepository _notifications;
    private readonly ISubscriptionEnforcementService _enforcement;
    private readonly ICacheService _cache;

    public TaskService(
        ITaskRepository tasks,
        IAuditLogRepository audit,
        INotificationRepository notifications,
        ISubscriptionEnforcementService enforcement,
        ICacheService cache)
    {
        _tasks = tasks;
        _audit = audit;
        _notifications = notifications;
        _enforcement = enforcement;
        _cache = cache;
    }

    public async Task<(IEnumerable<TaskResponseDto> Items, int Total)> GetAllAsync(TaskFilterDto filter, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        // Labour sees only their assigned tasks
        if (currentUser.IsLabour)
            filter.AssignedTo = currentUser.UserId;

        var filterHash = CacheFilterHelper.GetFilterHash(filter);
        var cacheKey = CacheKeys.Tasks.List(orgId, filter.AssignedTo, filterHash);

        var cached = await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                var items = (await _tasks.GetByFilterAsync(orgId, filter)).Select(TaskMapper.ToResponse).ToList();
                var total = await _tasks.GetCountAsync(orgId, filter);
                return (Items: items, Total: total);
            },
            CacheDurations.Operational,
            CacheDurations.OperationalSliding);

        return (cached.Items, cached.Total);
    }

    public async Task<TaskResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser)
    {
        var cacheKey = CacheKeys.Tasks.ById(id);
        var task = await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _tasks.GetByIdAsync(id),
            CacheDurations.Operational,
            CacheDurations.OperationalSliding) ?? throw new NotFoundException("Task", id);

        ResourceGuard.EnsureOrgAccess(task.OrgId, currentUser, "task");

        return TaskMapper.ToResponse(task);
    }

    public async Task<TaskResponseDto> CreateAsync(CreateTaskDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "tasks");
        }

        var task = TaskMapper.ToEntity(dto, orgId, currentUser.UserId);
        var id = await _tasks.CreateAsync(task);

        // Notify assigned user
        if (dto.AssignedTo.HasValue)
        {
            await _notifications.CreateAsync(new Notification
            {
                OrgId = orgId,
                UserId = dto.AssignedTo.Value,
                Title = "New Task Assigned",
                Message = $"You have been assigned: {dto.Title}",
                Type = AppConstants.NotificationType.TaskAssigned,
                ReferenceEntity = "Task",
                ReferenceId = id
            });
        }

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "Tasks",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Created task '{task.Title}' on project #{task.ProjectId}",
                payload: new
                {
                    task.Id,
                    task.ProjectId,
                    task.Title,
                    task.Description,
                    task.Priority,
                    task.Status,
                    task.AssignedTo,
                    task.StartDate,
                    task.DueDate
                }
            )
        });

        _cache.RemoveByPrefix(CacheKeys.Tasks.OrgPrefix(orgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(orgId));

        var created = await _tasks.GetByIdAsync(id);
        return TaskMapper.ToResponse(created!);
    }

    public async Task UpdateAsync(int id, UpdateTaskDto dto, ICurrentUserService currentUser)
    {
        var task = await _tasks.GetByIdAsync(id) ?? throw new NotFoundException("Task", id);
        ResourceGuard.EnsureOrgAccess(task.OrgId, currentUser, "task");

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(task.OrgId);
        }

        task.Title = dto.Title;
        task.Description = dto.Description;
        task.AssignedTo = dto.AssignedTo;
        task.Priority = dto.Priority;
        task.Status = dto.Status;
        task.Progress = dto.Progress;
        task.StartDate = dto.StartDate;
        task.DueDate = dto.DueDate;
        task.CompletionDate = dto.CompletionDate;

        await _tasks.UpdateAsync(task);
        _cache.Remove(CacheKeys.Tasks.ById(id));
        _cache.RemoveByPrefix(CacheKeys.Tasks.OrgPrefix(task.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(task.OrgId));

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Title", task.Title, dto.Title);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Description", task.Description, dto.Description);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "AssignedTo", task.AssignedTo, dto.AssignedTo);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Priority", task.Priority, dto.Priority);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Status", task.Status, dto.Status);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Progress", task.Progress, dto.Progress);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "StartDate", task.StartDate, dto.StartDate);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "DueDate", task.DueDate, dto.DueDate);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "CompletionDate", task.CompletionDate, dto.CompletionDate);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = task.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "Tasks",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Updated task '{task.Title}' (ID: #{id})",
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task UpdateStatusAsync(int id, UpdateTaskStatusDto dto, ICurrentUserService currentUser)
    {
        var task = await _tasks.GetByIdAsync(id) ?? throw new NotFoundException("Task", id);
        ResourceGuard.EnsureOrgAccess(task.OrgId, currentUser, "task");

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(task.OrgId);
        }

        // Labour can only update tasks assigned to them
        if (currentUser.IsLabour && task.AssignedTo != currentUser.UserId)
            throw new ForbiddenException("You can only update tasks assigned to you.");

        var oldStatus = task.Status;
        var oldProgress = task.Progress;

        await _tasks.UpdateStatusAsync(id, dto.Status, dto.Progress);
        _cache.Remove(CacheKeys.Tasks.ById(id));
        _cache.RemoveByPrefix(CacheKeys.Tasks.OrgPrefix(task.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(task.OrgId));

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Status", oldStatus, dto.Status);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Progress", oldProgress, dto.Progress);

        if (dto.Status == AppConstants.TaskStatus.Completed && task.AssignedBy.HasValue && task.AssignedBy.Value != currentUser.UserId)
        {
            await _notifications.CreateAsync(new Notification
            {
                OrgId = task.OrgId,
                UserId = task.AssignedBy.Value,
                Title = "Task Completed",
                Message = $"Task '{task.Title}' was marked completed by {currentUser.FullName}.",
                Type = AppConstants.NotificationType.TaskUpdate,
                ReferenceEntity = "Task",
                ReferenceId = id
            });
        }

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = task.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.StatusChanged,
            Entity = "Tasks",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Changed status of task '{task.Title}' from {oldStatus} to {dto.Status}",
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task DeleteAsync(int id, ICurrentUserService currentUser)
    {
        var task = await _tasks.GetByIdAsync(id) ?? throw new NotFoundException("Task", id);
        ResourceGuard.EnsureOrgAccess(task.OrgId, currentUser, "task");

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(task.OrgId);
        }

        await _tasks.DeleteAsync(id);
        _cache.Remove(CacheKeys.Tasks.ById(id));
        _cache.Remove(CacheKeys.Tasks.Comments(id));
        _cache.RemoveByPrefix(CacheKeys.Tasks.OrgPrefix(task.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(task.OrgId));

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = task.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Deleted,
            Entity = "Tasks",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Deleted task '{task.Title}' (ID: #{id})",
                previousState: task
            )
        });
    }

    public async Task<IEnumerable<TaskCommentResponseDto>> GetCommentsAsync(int taskId)
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.Tasks.Comments(taskId),
            async () => (await _tasks.GetCommentsAsync(taskId)).Select(TaskMapper.ToCommentResponse).ToList(),
            CacheDurations.Operational,
            CacheDurations.OperationalSliding);
    }

    public async Task<TaskCommentResponseDto> AddCommentAsync(int taskId, string comment, ICurrentUserService currentUser)
    {
        if (string.IsNullOrWhiteSpace(comment))
            throw new BadRequestException("Comment cannot be empty");

        var task = await _tasks.GetByIdAsync(taskId) ?? throw new NotFoundException("Task", taskId);
        ResourceGuard.EnsureOrgAccess(task.OrgId, currentUser, "task");

        var c = new TaskComment
        {
            TaskId = taskId,
            UserId = currentUser.UserId,
            Comment = comment.Trim()
        };

        var id = await _tasks.AddCommentAsync(c);
        _cache.Remove(CacheKeys.Tasks.Comments(taskId));

        if (task.AssignedTo.HasValue && task.AssignedTo.Value != currentUser.UserId)
        {
            await _notifications.CreateAsync(new Notification
            {
                OrgId = task.OrgId,
                UserId = task.AssignedTo.Value,
                Title = "New Comment on Task",
                Message = $"{currentUser.FullName} commented on: {task.Title}",
                Type = AppConstants.NotificationType.TaskUpdate,
                ReferenceEntity = "Task",
                ReferenceId = taskId
            });
        }

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = task.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.CommentAdded,
            Entity = "Tasks",
            EntityId = taskId,
            Details = AuditPayloadBuilder.Build(
                summary: $"{currentUser.FullName} commented on task '{task.Title}'",
                payload: new { taskId, task.Title, comment = comment.Trim() }
            )
        });

        return new TaskCommentResponseDto
        {
            Id = id,
            TaskId = taskId,
            UserId = currentUser.UserId,
            UserName = currentUser.FullName,
            Comment = comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };
    }
}
