using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Issues;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface ISiteIssueService
{
    Task<(IEnumerable<IssueResponseDto> Items, int Total)> GetAllAsync(IssueFilterDto filter, ICurrentUserService currentUser);
    Task<IssueResponseDto> GetByIdAsync(int id);
    Task<IssueResponseDto> CreateAsync(CreateIssueDto dto, ICurrentUserService currentUser);
    Task UpdateAsync(int id, UpdateIssueDto dto, ICurrentUserService currentUser);
    Task UpdateStatusAsync(int id, UpdateIssueStatusDto dto, ICurrentUserService currentUser);
    Task DeleteAsync(int id, ICurrentUserService currentUser);
}

public class SiteIssueService : ISiteIssueService
{
    private readonly ISiteIssueRepository _issues;
    private readonly INotificationRepository _notifications;
    private readonly IAuditLogRepository _audit;
    private readonly ISubscriptionEnforcementService _enforcement;

    public SiteIssueService(
        ISiteIssueRepository issues,
        INotificationRepository notifications,
        IAuditLogRepository audit,
        ISubscriptionEnforcementService enforcement)
    {
        _issues = issues;
        _notifications = notifications;
        _audit = audit;
        _enforcement = enforcement;
    }

    public async Task<(IEnumerable<IssueResponseDto> Items, int Total)> GetAllAsync(IssueFilterDto filter, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);
        var items = await _issues.GetByFilterAsync(orgId, filter);
        var total = await _issues.GetCountAsync(orgId, filter);
        return (items.Select(SiteIssueMapper.ToResponse), total);
    }

    public async Task<IssueResponseDto> GetByIdAsync(int id)
    {
        var issue = await _issues.GetByIdAsync(id) ?? throw new NotFoundException("SiteIssue", id);
        return SiteIssueMapper.ToResponse(issue);
    }

    public async Task<IssueResponseDto> CreateAsync(CreateIssueDto dto, ICurrentUserService currentUser)
    {
        var orgId = ResourceGuard.RequireOrgId(currentUser);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceFeatureAccessAsync(orgId, "issues");
        }

        var issue = SiteIssueMapper.ToEntity(dto, orgId, currentUser.UserId);
        var id = await _issues.CreateAsync(issue);

        if (dto.AssignedTo.HasValue)
        {
            await _notifications.CreateAsync(new Notification
            {
                OrgId = orgId,
                UserId = dto.AssignedTo.Value,
                Title = "Site Issue Assigned",
                Message = $"Issue assigned: {dto.Title}",
                Type = AppConstants.NotificationType.SiteIssue,
                ReferenceEntity = "SiteIssue",
                ReferenceId = id
            });
        }

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "SiteIssues",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Reported site issue '{dto.Title}' ({dto.Priority}) on project #{dto.ProjectId}",
                payload: dto
            )
        });

        var created = await _issues.GetByIdAsync(id);
        return SiteIssueMapper.ToResponse(created!);
    }

    public async Task UpdateAsync(int id, UpdateIssueDto dto, ICurrentUserService currentUser)
    {
        var issue = await _issues.GetByIdAsync(id) ?? throw new NotFoundException("SiteIssue", id);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(currentUser.OrgId ?? issue.OrgId);
        }

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Title", issue.Title, dto.Title);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Description", issue.Description, dto.Description);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Priority", issue.Priority, dto.Priority);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Status", issue.Status, dto.Status);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "AssignedTo", issue.AssignedTo, dto.AssignedTo);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ResolutionNotes", issue.ResolutionNotes, dto.ResolutionNotes);

        issue.Title = dto.Title;
        issue.Description = dto.Description;
        issue.Priority = dto.Priority;
        issue.Status = dto.Status;
        issue.AssignedTo = dto.AssignedTo;
        issue.ResolutionNotes = dto.ResolutionNotes;

        await _issues.UpdateAsync(issue);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId ?? issue.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Updated,
            Entity = "SiteIssues",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Updated issue '{issue.Title}' (ID: #{id})",
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task UpdateStatusAsync(int id, UpdateIssueStatusDto dto, ICurrentUserService currentUser)
    {
        var issue = await _issues.GetByIdAsync(id) ?? throw new NotFoundException("SiteIssue", id);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(currentUser.OrgId ?? issue.OrgId);
        }

        var oldStatus = issue.Status;

        await _issues.UpdateStatusAsync(id, dto.Status, dto.ResolutionNotes);

        var diffs = new Dictionary<string, object>();
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "Status", oldStatus, dto.Status);
        AuditPayloadBuilder.AddDiffIfChanged(diffs, "ResolutionNotes", issue.ResolutionNotes, dto.ResolutionNotes);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId ?? issue.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.StatusChanged,
            Entity = "SiteIssues",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Changed issue status to '{dto.Status}' for '{issue.Title}'",
                payload: dto,
                diffs: diffs
            )
        });
    }

    public async Task DeleteAsync(int id, ICurrentUserService currentUser)
    {
        var issue = await _issues.GetByIdAsync(id) ?? throw new NotFoundException("SiteIssue", id);

        if (!currentUser.IsSuperAdmin)
        {
            await _enforcement.EnforceActiveSubscriptionAsync(currentUser.OrgId ?? issue.OrgId);
        }

        await _issues.DeleteAsync(id);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = currentUser.OrgId ?? issue.OrgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Deleted,
            Entity = "SiteIssues",
            EntityId = id,
            Details = AuditPayloadBuilder.Build(
                summary: $"Deleted site issue '{issue.Title}'",
                previousState: issue
            )
        });
    }
}
