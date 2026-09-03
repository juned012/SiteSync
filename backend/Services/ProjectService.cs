using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Projects;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface IProjectService
{
    Task<(IEnumerable<ProjectResponseDto> Items, int Total)> GetAllAsync(ProjectFilterDto filter, ICurrentUserService currentUser);
    Task<ProjectResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser);
    Task<ProjectResponseDto> CreateAsync(CreateProjectDto dto, ICurrentUserService currentUser);
    Task UpdateAsync(int id, UpdateProjectDto dto, ICurrentUserService currentUser);
    Task DeleteAsync(int id, ICurrentUserService currentUser);
    Task<IEnumerable<ProjectAssignment>> GetTeamAsync(int projectId);
    Task AssignUserAsync(int projectId, int userId, ICurrentUserService currentUser);
    Task UnassignUserAsync(int projectId, int userId, ICurrentUserService? currentUser = null);
    Task<string> GetNextProjectCodeAsync(ICurrentUserService currentUser);
}

public class ProjectService : IProjectService
{
    private readonly IProjectRepository _projects;
    private readonly IAuditLogRepository _audit;
    private readonly INotificationRepository _notifications;

    public ProjectService(IProjectRepository projects, IAuditLogRepository audit, INotificationRepository notifications)
    {
        _projects = projects;
        _audit = audit;
        _notifications = notifications;
    }

    public async Task<string> GetNextProjectCodeAsync(ICurrentUserService currentUser)
    {
        var orgId = currentUser.OrgId ?? 1;
        return await _projects.GenerateNextProjectCodeAsync(orgId);
    }

    public async Task<(IEnumerable<ProjectResponseDto> Items, int Total)> GetAllAsync(ProjectFilterDto filter, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        IEnumerable<Project> items;
        int total;

        // Labour and Supervisor only see assigned projects
        if (currentUser.IsLabour || currentUser.IsSupervisor)
        {
            items = await _projects.GetByUserAssignmentAsync(currentUser.UserId);
            total = items.Count();
        }
        else
        {
            items = await _projects.GetByOrgIdAsync(orgId, filter);
            total = await _projects.GetCountByOrgAsync(orgId, filter);
        }

        return (items.Select(ProjectMapper.ToResponse), total);
    }

    public async Task<ProjectResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser)
    {
        var project = await _projects.GetByIdAsync(id) ?? throw new NotFoundException("Project", id);
        ResourceGuard.EnsureOrgAccess(project.OrgId, currentUser, "project");

        return ProjectMapper.ToResponse(project);
    }

    public async Task<ProjectResponseDto> CreateAsync(CreateProjectDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        var projectCode = !string.IsNullOrWhiteSpace(dto.ProjectCode)
            ? dto.ProjectCode.Trim()
            : await _projects.GenerateNextProjectCodeAsync(orgId);

        var project = ProjectMapper.ToEntity(dto, orgId, projectCode);
        var id = await _projects.CreateAsync(project);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "Projects",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Created project '{project.Name}' ({project.ProjectCode})",
                payload: new
                {
                    project.Id,
                    project.ProjectCode,
                    project.Name,
                    project.City,
                    project.Address,
                    project.ProjectType,
                    project.ClientName,
                    project.Budget,
                    project.Status,
                    project.StartDate,
                    project.ExpectedEndDate
                }
            )
        });

        var created = await _projects.GetByIdAsync(id);
        return ProjectMapper.ToResponse(created!);
    }

    public async Task UpdateAsync(int id, UpdateProjectDto dto, ICurrentUserService currentUser)
    {
        var project = await _projects.GetByIdAsync(id) ?? throw new NotFoundException("Project", id);
        ResourceGuard.EnsureOrgAccess(project.OrgId, currentUser, "project");

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Name", project.Name, dto.Name);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ClientName", project.ClientName, dto.ClientName);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ClientPhone", project.ClientPhone, dto.ClientPhone);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ClientEmail", project.ClientEmail, dto.ClientEmail);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ProjectType", project.ProjectType, dto.ProjectType);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Address", project.Address, dto.Address);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "City", project.City, dto.City);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Description", project.Description, dto.Description);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "StartDate", project.StartDate, dto.StartDate);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ExpectedEndDate", project.ExpectedEndDate, dto.ExpectedEndDate);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ActualEndDate", project.ActualEndDate, dto.ActualEndDate);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Budget", project.Budget, dto.Budget);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Progress", project.Progress, dto.Progress);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Status", project.Status, dto.Status);

        project.Name = dto.Name;
        project.ClientName = dto.ClientName;
        project.ClientPhone = dto.ClientPhone;
        project.ClientEmail = dto.ClientEmail;
        project.ProjectType = dto.ProjectType;
        project.Address = dto.Address;
        project.City = dto.City;
        project.Description = dto.Description;
        project.StartDate = dto.StartDate;
        project.ExpectedEndDate = dto.ExpectedEndDate;
        project.ActualEndDate = dto.ActualEndDate;
        project.Budget = dto.Budget;
        project.Progress = dto.Progress;
        project.Status = dto.Status;

        await _projects.UpdateAsync(project);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = project.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "Projects",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Updated project '{project.Name}' ({project.ProjectCode})",
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task DeleteAsync(int id, ICurrentUserService currentUser)
    {
        var project = await _projects.GetByIdAsync(id) ?? throw new NotFoundException("Project", id);
        ResourceGuard.EnsureOrgAccess(project.OrgId, currentUser, "project");

        await _projects.DeleteAsync(id);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = project.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Deleted,
            Entity = "Projects",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Deleted project '{project.Name}' ({project.ProjectCode})",
                previousState: project
            )
        });
    }

    public async Task<IEnumerable<ProjectAssignment>> GetTeamAsync(int projectId)
    {
        return await _projects.GetAssignmentsAsync(projectId);
    }

    public async Task AssignUserAsync(int projectId, int userId, ICurrentUserService currentUser)
    {
        var project = await _projects.GetByIdAsync(projectId) ?? throw new NotFoundException("Project", projectId);
        ResourceGuard.EnsureOrgAccess(project.OrgId, currentUser, "project");

        await _projects.AssignUserAsync(projectId, userId);

        await _notifications.CreateAsync(new Notification
        {
            OrgId = project.OrgId,
            UserId = userId,
            Title = "Assigned to Project",
            Message = $"You have been assigned to project: {project.Name}",
            Type = AppConstants.NotificationType.ProjectAssignment,
            ReferenceEntity = "Project",
            ReferenceId = projectId
        });

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = project.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Assigned,
            Entity = "Projects",
            EntityId = projectId,
            Details = AuditPayloadBuilder.Build(
                summary: $"Assigned user #{userId} to project '{project.Name}'",
                payload: new { ProjectId = projectId, UserId = userId }
            )
        });
    }

    public async Task UnassignUserAsync(int projectId, int userId, ICurrentUserService? currentUser = null)
    {
        var project = await _projects.GetByIdAsync(projectId);
        await _projects.UnassignUserAsync(projectId, userId);

        if (project != null)
        {
            await _audit.CreateAsync(new AuditLog
            {
                OrgId = project.OrgId,
                UserId = currentUser?.UserId,
                Action = AppConstants.AuditAction.Unassigned,
                Entity = "Projects",
                EntityId = projectId,
                Details = AuditPayloadBuilder.Build(
                    summary: $"Unassigned user #{userId} from project '{project.Name}'",
                    payload: new { ProjectId = projectId, UserId = userId }
                )
            });
        }
    }
}
