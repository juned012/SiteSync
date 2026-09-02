using SiteSync.API.DTOs.Notifications;
using SiteSync.API.Models;

namespace SiteSync.API.Mappers;

public static class NotificationMapper
{
    public static NotificationResponseDto ToResponse(Notification n) => new()
    {
        Id = n.Id,
        UserId = n.UserId,
        Title = n.Title,
        Message = n.Message,
        Type = n.Type,
        IsRead = n.IsRead,
        ReferenceEntity = n.ReferenceEntity,
        ReferenceId = n.ReferenceId,
        CreatedAt = n.CreatedAt
    };

    public static AnnouncementResponseDto ToAnnouncementResponse(Announcement a) => new()
    {
        Id = a.Id,
        OrgId = a.OrgId,
        Title = a.Title,
        Message = a.Message,
        TargetRole = a.TargetRole,
        ProjectId = a.ProjectId,
        ProjectName = a.ProjectName,
        CreatedBy = a.CreatedBy,
        CreatedByName = a.CreatedByName,
        CreatedAt = a.CreatedAt
    };
}
