using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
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
    private readonly ISubscriptionEnforcementService _enforcement;
    private readonly ICacheService _cache;

    public ProjectService(
        IProjectRepository projects,
        IAuditLogRepository audit,
        INotificationRepository notifications,
        ISubscriptionEnforcementService enforcement,
        ICacheService cache)
    {
        _projects = projects;
        _audit = audit;
        _notifications = notifications;
        _enforcement = enforcement;
        _cache = cache;
    }

    public async Task<string> GetNextProjectCodeAsync(ICurrentUserService currentUser)
    {
        var orgId = currentUser.OrgId ?? 1;
        return await _projects.GenerateNextProjectCodeAsync(orgId);
    }

    public async Task<(IEnumerable<ProjectResponseDto> Items, int Total)> GetAllAsync(ProjectFilterDto filter, ICurrentUserService currentUser)
    {
        var orgId = currentUser.IsSuperAdmin ? (filter.OrgId ?? currentUser.OrgId ?? 0) : ResourceGuard.RequireOrgId(currentUser);
        var filterHash = CacheFilterHelper.GetFilterHash(filter);
        var cacheKey = CacheKeys.Projects.List(orgId, currentUser.Role, currentUser.UserId, filterHash);

        var cached = await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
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

                return (Items: items.Select(ProjectMapper.ToResponse).ToList(), Total: total);
            },
            CacheDurations.Projects,
            CacheDurations.ProjectsSliding);

        return (cached.Items, cached.Total);
    }

    public async Task<ProjectResponseDto> GetByIdAsync(int id, ICurrentUserService currentUser)
    {
        var cacheKey = CacheKeys.Projects.ById(id);
        var project = await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _projects.GetByIdAsync(id),
            CacheDurations.Projects,
            CacheDurations.ProjectsSliding) ?? throw new NotFoundException("Project", id);

        ResourceGuard.EnsureOrgAccess(project.OrgId, currentUser, "project");

        return ProjectMapper.ToResponse(project);
    }

    public async Task<ProjectResponseDto> CreateAsync(CreateProjectDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        // Enforce subscription plan project quota (skip for SuperAdmin)
        if (!currentUser.IsSuperAdmin)
            await _enforcement.EnforceProjectQuotaAsync(orgId);

        var projectCode = !string.IsNullOrWhiteSpace(dto.ProjectCode)
            ? dto.ProjectCode.Trim()
            : await _projects.GenerateNextProjectCodeAsync(orgId);

        if (!string.IsNullOrWhiteSpace(dto.ClientPhone))
            dto.ClientPhone = PhoneNumberValidator.NormalizeAndValidate(dto.ClientPhone);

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

        _cache.RemoveByPrefix(CacheKeys.Projects.OrgPrefix(orgId));
        _cache.Remove(CacheKeys.Subscriptions.UsageByOrg(orgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(orgId));

        var created = await _projects.GetByIdAsync(id);
        return ProjectMapper.ToResponse(created!);
    }

    public async Task UpdateAsync(int id, UpdateProjectDto dto, ICurrentUserService currentUser)
    {
        var project = await _projects.GetByIdAsync(id) ?? throw new NotFoundException("Project", id);
        ResourceGuard.EnsureOrgAccess(project.OrgId, currentUser, "project");

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(project.OrgId);
        }

        var diffs = new Dictionary<string, object>();

        if (currentUser.IsSupervisor)
        {
            // Verify supervisor is assigned to this project
            var assigned = await _projects.GetByUserAssignmentAsync(currentUser.UserId);
            if (!assigned.Any(p => p.Id == id))
            {
                throw new ForbiddenException("Access denied. You can only update sites assigned to you.");
            }

            // Supervisors cannot cancel a project (only Managers/Company Owners can cancel contracts)
            if (string.Equals(dto.Status, AppConstants.ProjectStatus.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                throw new ForbiddenException("Site Supervisors cannot cancel a project. Only Project Managers or Company Owners can cancel a project.");
            }

            // Supervisor limited update: only Progress, Status, Site Remarks, and Actual Completion Date
            AuditPayloadBuilder.AddDiffIfChanged(diffs, "Progress", project.Progress, dto.Progress);
            AuditPayloadBuilder.AddDiffIfChanged(diffs, "Status", project.Status, dto.Status);
            AuditPayloadBuilder.AddDiffIfChanged(diffs, "Description", project.Description, dto.Description);
            AuditPayloadBuilder.AddDiffIfChanged(diffs, "ActualEndDate", project.ActualEndDate, dto.ActualEndDate);

            project.Progress = dto.Progress;
            project.Status = dto.Status;
            project.Description = dto.Description;
            project.ActualEndDate = dto.ActualEndDate;

            // If marked as COMPLETED and actual end date was not provided, set to current timestamp
            if (project.Status == AppConstants.ProjectStatus.Completed && project.ActualEndDate == null)
            {
                project.ActualEndDate = DateTime.UtcNow;
            }
        }
        else
        {
            // Manager / Admin / SuperAdmin full update
            if (!string.IsNullOrWhiteSpace(dto.Name))
            {
                AuditPayloadBuilder.AddDiffIfChanged(diffs, "Name", project.Name, dto.Name);
                project.Name = dto.Name;
            }

            if (!string.IsNullOrWhiteSpace(dto.ClientPhone))
            {
                dto.ClientPhone = PhoneNumberValidator.NormalizeAndValidate(dto.ClientPhone);
                AuditPayloadBuilder.AddDiffIfChanged(diffs, "ClientPhone", project.ClientPhone, dto.ClientPhone);
                project.ClientPhone = dto.ClientPhone;
            }

            if (!string.IsNullOrWhiteSpace(dto.ClientEmail))
            {
                AuditPayloadBuilder.AddDiffIfChanged(diffs, "ClientEmail", project.ClientEmail, dto.ClientEmail);
                project.ClientEmail = dto.ClientEmail;
            }

            project.ClientName = dto.ClientName;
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
        }

        await _projects.UpdateAsync(project);
        _cache.Remove(CacheKeys.Projects.ById(id));
        _cache.RemoveByPrefix(CacheKeys.Projects.OrgPrefix(project.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(project.OrgId));

        var summary = currentUser.IsSupervisor
            ? $"Supervisor '{currentUser.FullName}' updated site progress ({project.Progress}%) & status [{project.Status}] for '{project.Name}' ({project.ProjectCode})"
            : $"Updated project '{project.Name}' ({project.ProjectCode})";

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = project.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "Projects",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: summary,
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task DeleteAsync(int id, ICurrentUserService currentUser)
    {
        var project = await _projects.GetByIdAsync(id) ?? throw new NotFoundException("Project", id);
        ResourceGuard.EnsureOrgAccess(project.OrgId, currentUser, "project");

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(project.OrgId);
        }

        await _projects.DeleteAsync(id);
        _cache.Remove(CacheKeys.Projects.ById(id));
        _cache.Remove(CacheKeys.Projects.Team(id));
        _cache.RemoveByPrefix(CacheKeys.Projects.OrgPrefix(project.OrgId));
        _cache.Remove(CacheKeys.Subscriptions.UsageByOrg(project.OrgId));
        _cache.Remove(CacheKeys.Dashboard.Admin(project.OrgId));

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
        return await _cache.GetOrCreateAsync(
            CacheKeys.Projects.Team(projectId),
            async () => (await _projects.GetAssignmentsAsync(projectId)).ToList(),
            CacheDurations.Projects,
            CacheDurations.ProjectsSliding);
    }

    public async Task AssignUserAsync(int projectId, int userId, ICurrentUserService currentUser)
    {
        var project = await _projects.GetByIdAsync(projectId) ?? throw new NotFoundException("Project", projectId);
        ResourceGuard.EnsureOrgAccess(project.OrgId, currentUser, "project");

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(project.OrgId);
        }

        await _projects.AssignUserAsync(projectId, userId);
        _cache.Remove(CacheKeys.Projects.Team(projectId));
        _cache.RemoveByPrefix(CacheKeys.Projects.OrgPrefix(project.OrgId));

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
            _cache.Remove(CacheKeys.Projects.Team(projectId));
            _cache.RemoveByPrefix(CacheKeys.Projects.OrgPrefix(project.OrgId));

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
