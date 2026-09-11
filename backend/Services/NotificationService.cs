using SiteSync.API.Auth;
using SiteSync.API.Common;
using SiteSync.API.Common.Caching;
using SiteSync.API.Common.Security;
using SiteSync.API.DTOs.Notifications;
using SiteSync.API.Mappers;
using SiteSync.API.Models;
using SiteSync.API.Repositories.Interfaces;

namespace SiteSync.API.Services;

public interface INotificationService
{
    Task<IEnumerable<NotificationResponseDto>> GetMyNotificationsAsync(int limit, ICurrentUserService currentUser);
    Task<int> GetUnreadCountAsync(ICurrentUserService currentUser);
    Task MarkAsReadAsync(int id, ICurrentUserService currentUser);
    Task MarkAllAsReadAsync(ICurrentUserService currentUser);
    Task DeleteNotificationAsync(int id, ICurrentUserService currentUser);
    Task ClearAllNotificationsAsync(ICurrentUserService currentUser);
    Task<IEnumerable<AnnouncementResponseDto>> GetAnnouncementsAsync(ICurrentUserService currentUser);
    Task<int> CreateAnnouncementAsync(CreateAnnouncementDto dto, ICurrentUserService currentUser);
    Task DeleteAnnouncementAsync(int id, ICurrentUserService currentUser);
}

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notifications;
    private readonly IUserRepository _users;
    private readonly IAuditLogRepository _audit;
    private readonly IProjectRepository _projects;
    private readonly ICacheService _cache;

    public NotificationService(
        INotificationRepository notifications,
        IUserRepository users,
        IAuditLogRepository audit,
        IProjectRepository projects,
        ICacheService cache)
    {
        _notifications = notifications;
        _users = users;
        _audit = audit;
        _projects = projects;
        _cache = cache;
    }

    public async Task<IEnumerable<NotificationResponseDto>> GetMyNotificationsAsync(int limit, ICurrentUserService currentUser)
    {
        var cacheKey = CacheKeys.Notifications.UserList(currentUser.UserId, limit);

        return await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                var items = await _notifications.GetByUserIdAsync(currentUser.UserId, limit);
                return items.Select(n =>
                {
                    var dto = NotificationMapper.ToResponse(n);
                    dto.TimeAgo = GetTimeAgo(n.CreatedAt);
                    return dto;
                });
            },
            CacheDurations.Notifications
        );
    }

    public async Task<int> GetUnreadCountAsync(ICurrentUserService currentUser)
    {
        var cacheKey = CacheKeys.Notifications.UserUnread(currentUser.UserId);

        return await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _notifications.GetUnreadCountAsync(currentUser.UserId),
            CacheDurations.Notifications
        );
    }

    public async Task MarkAsReadAsync(int id, ICurrentUserService currentUser)
    {
        await _notifications.MarkAsReadAsync(id, currentUser.UserId);
        _cache.RemoveByPrefix(CacheKeys.Notifications.UserPrefix(currentUser.UserId));
    }

    public async Task MarkAllAsReadAsync(ICurrentUserService currentUser)
    {
        await _notifications.MarkAllAsReadAsync(currentUser.UserId);
        _cache.RemoveByPrefix(CacheKeys.Notifications.UserPrefix(currentUser.UserId));
    }

    public async Task DeleteNotificationAsync(int id, ICurrentUserService currentUser)
    {
        await _notifications.DeleteAsync(id, currentUser.UserId);
        _cache.RemoveByPrefix(CacheKeys.Notifications.UserPrefix(currentUser.UserId));
    }

    public async Task ClearAllNotificationsAsync(ICurrentUserService currentUser)
    {
        await _notifications.ClearAllAsync(currentUser.UserId);
        _cache.RemoveByPrefix(CacheKeys.Notifications.UserPrefix(currentUser.UserId));
    }

    public async Task<IEnumerable<AnnouncementResponseDto>> GetAnnouncementsAsync(ICurrentUserService currentUser)
    {
        var orgId = currentUser.IsSuperAdmin ? 0 : ResourceGuard.RequireOrgId(currentUser);
        var role = currentUser.IsSuperAdmin ? null : currentUser.Role;
        var cacheKey = CacheKeys.Notifications.Announcements(orgId, role);

        return await _cache.GetOrCreateAsync(
            cacheKey,
            async () =>
            {
                var items = await _notifications.GetAnnouncementsAsync(orgId, role);
                return items.Select(NotificationMapper.ToAnnouncementResponse);
            },
            CacheDurations.Announcements,
            CacheDurations.AnnouncementsSliding
        );
    }

    public async Task<int> CreateAnnouncementAsync(CreateAnnouncementDto dto, ICurrentUserService currentUser)
    {
        // Enforce role restriction: Only SuperAdmin, CompanyOwner, and Manager can create broadcast announcements
        if (!currentUser.IsSuperAdmin && !currentUser.IsCompanyOwner && !currentUser.IsManager)
        {
            throw new ForbiddenException("Only company owners and managers are authorized to broadcast announcements.");
        }

        var orgId = currentUser.IsSuperAdmin ? (currentUser.OrgId ?? 1) : ResourceGuard.RequireOrgId(currentUser);
        var targetRole = string.IsNullOrWhiteSpace(dto.TargetRole) || dto.TargetRole == "ALL" ? null : dto.TargetRole;

        // Verify that Admin / Manager can only broadcast within their own organization
        if (!currentUser.IsSuperAdmin && dto.ProjectId.HasValue && dto.ProjectId.Value > 0)
        {
            var project = await _projects.GetByIdAsync(dto.ProjectId.Value);
            if (project == null || project.OrgId != orgId)
            {
                throw new ForbiddenException("You can only broadcast announcements to projects within your own organization.");
            }
        }

        var announcement = new Announcement
        {
            OrgId = orgId,
            Title = dto.Title.Trim(),
            Message = dto.Message.Trim(),
            TargetRole = targetRole,
            ProjectId = dto.ProjectId,
            CreatedBy = currentUser.UserId
        };

        var announcementId = await _notifications.CreateAnnouncementAsync(announcement);

        // Fetch targeted recipients across organization or entire platform for SuperAdmin
        IEnumerable<User> targetUsers;
        if (currentUser.IsSuperAdmin)
        {
            var filter = new DTOs.Users.UserFilterDto
            {
                IsActive = true,
                Role = targetRole
            };
            targetUsers = await _users.GetAllAsync(filter);
        }
        else if (dto.ProjectId.HasValue && dto.ProjectId.Value > 0)
        {
            var projectUsers = (await _users.GetByProjectIdAsync(dto.ProjectId.Value)).ToList();
            if (!string.IsNullOrEmpty(targetRole))
            {
                targetUsers = projectUsers.Where(u => string.Equals(u.Role, targetRole, StringComparison.OrdinalIgnoreCase) && u.OrgId == orgId);
            }
            else
            {
                targetUsers = projectUsers.Where(u => u.OrgId == orgId);
            }
        }
        else
        {
            var filter = new DTOs.Users.UserFilterDto
            {
                OrgId = orgId,
                IsActive = true,
                Role = targetRole
            };
            targetUsers = await _users.GetByOrgIdAsync(orgId, filter);
        }

        // Broadcast notifications to all targeted users
        var userList = targetUsers.ToList();
        if (userList.Any())
        {
            var notifs = userList.Select(u => new Notification
            {
                OrgId = u.OrgId ?? orgId,
                UserId = u.Id,
                Title = $"📢 {dto.Title}",
                Message = dto.Message,
                Type = AppConstants.NotificationType.Announcement,
                ReferenceEntity = "Announcement",
                ReferenceId = announcementId,
                IsRead = false
            });

            await _notifications.CreateBatchAsync(notifs);

            foreach (var u in userList)
            {
                _cache.RemoveByPrefix(CacheKeys.Notifications.UserPrefix(u.Id));
            }
        }

        // Invalidate announcements cache
        _cache.RemoveByPrefix(CacheKeys.Notifications.AnnouncementsPrefix);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Created,
            Entity = "Announcement",
            EntityId = announcementId,
            Details = $"Broadcasted announcement '{dto.Title}' to {(targetRole ?? "all workforce")}"
        });

        return announcementId;
    }

    public async Task DeleteAnnouncementAsync(int id, ICurrentUserService currentUser)
    {
        var orgId = currentUser.IsSuperAdmin ? (currentUser.OrgId ?? 0) : ResourceGuard.RequireOrgId(currentUser);
        await _notifications.DeleteAnnouncementAsync(id, orgId);

        // Invalidate announcements cache
        _cache.RemoveByPrefix(CacheKeys.Notifications.AnnouncementsPrefix);

        await _audit.CreateAsync(new AuditLog
        {
            OrgId = orgId,
            UserId = currentUser.UserId,
            Action = AppConstants.AuditAction.Deleted,
            Entity = "Announcement",
            EntityId = id,
            Details = $"Deleted announcement #{id}"
        });
    }

    private static string GetTimeAgo(DateTime dateTime)
    {
        var span = DateTime.UtcNow - dateTime;
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
        if (span.TotalDays < 7) return $"{(int)span.TotalDays}d ago";
        return dateTime.ToString("MMM dd");
    }
}

